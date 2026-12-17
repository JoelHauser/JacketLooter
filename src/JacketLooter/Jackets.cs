using System.Collections.Generic;
using System.Linq;
using EFT.Interactive;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace JacketLooter
{
    /// <summary>
    /// Finds the jackets hanging next to the one the player opened.
    ///
    /// What this relies on was read off the scene files of every map (2026-12-14), not assumed:
    /// each lootable jacket is a <see cref="LootableContainer"/> on a GameObject
    /// <c>jacket_0N_LOOTABLE</c> (layer 22, its own BoxCollider about 0.3 x 0.25 x 0.8 m), the
    /// child of the jacket's model <c>jacket_0N</c>, which also holds its three mesh children.
    /// The folders above the models are map organisation (<c>Sawmill_Containers</c> and the like),
    /// not one hanger per group, so a group can only be found by distance.
    ///
    /// Of the 286 jackets on the maps, 58 pairs and 4 threes hang within 1.25 m of each other
    /// (centre to centre); the rest hang alone. Jackets in a group hang at the same height,
    /// 0.25 to 1.2 m apart, and almost no jacket has a neighbour between 1.3 and 3 m.
    /// </summary>
    internal static class Jackets
    {
        /// <summary>
        /// Every container template with a jacket's name, from the server's items.json: the plain
        /// jacket, the Labyrinth's, and the three that hold keys or quest items. All are 2x2.
        /// </summary>
        private static readonly HashSet<string> TemplateIds = new HashSet<string>
        {
            "578f8778245977358849a9b5", // Jacket
            "5914944186f774189e5e76c2", // jacket_key204
            "5937ef2b86f77408a47244b3", // jacket_yellow_quest
            "59387ac686f77401442ddd61", // jacket_key114_feld
            "67adf4a95247ac91530fcec7"  // loot_container_labyrinth_jacket
        };

        // IL2CPP arrays, not C# ones: a C# array passed here is copied on the way in, and the
        // NonAlloc calls would fill the copy while these stayed empty.
        private static readonly Il2CppReferenceArray<Collider> OverlapBuffer = new Il2CppReferenceArray<Collider>(64);
        private static readonly Il2CppStructArray<RaycastHit> RayBuffer = new Il2CppStructArray<RaycastHit>(32);

        public static bool IsJacket(LootableContainer container)
        {
            if (container == null)
            {
                return false;
            }
            if (container.Template != null && TemplateIds.Contains(container.Template))
            {
                return true;
            }
            Item root = container.ItemOwner?.RootItem;
            return root != null && TemplateIds.Contains(root.TemplateId.ToString());
        }

        /// <summary>
        /// A jacket that can be shown: it has its loot (its item owner is created when the raid's
        /// loot is spawned), it is in the scene, and it is not locked.
        /// </summary>
        public static bool IsUsable(LootableContainer container)
        {
            return container != null
                   && container.ItemOwner != null
                   && container.ItemOwner.RootItem?.TryCast<SearchableItem>() != null
                   && container.gameObject.activeInHierarchy
                   && container.DoorState != EDoorState.Locked;
        }

        /// <summary>
        /// The opened jacket and the jackets within <paramref name="radius"/> of it, or of a jacket
        /// already found (so a row of three is found from either end), nearest first, at most
        /// <paramref name="maxJackets"/>. Nothing but the two jackets themselves may lie on the
        /// line between their centres, so a jacket on the other side of a wall is left out.
        ///
        /// Cost: one small sphere overlap per jacket found, once, when a jacket is opened.
        /// </summary>
        public static List<LootableContainer> FindGroup(LootableContainer opened, float radius, int maxJackets)
        {
            var group = new List<LootableContainer> { opened };
            var seen = new HashSet<LootableContainer> { opened };
            var queue = new Queue<LootableContainer>();
            queue.Enqueue(opened);

            // The layer the jackets' interaction colliders are on, taken from the jacket the player
            // just opened rather than from a named mask, so a mask that silently excludes it
            // cannot turn this into a no-op.
            int jacketMask = 1 << opened.gameObject.layer;

            while (queue.Count > 0 && group.Count < maxJackets * 2)
            {
                LootableContainer current = queue.Dequeue();
                Vector3 centre = Centre(current);

                int count = Physics.OverlapSphereNonAlloc(
                    centre, radius, OverlapBuffer, jacketMask, QueryTriggerInteraction.Collide);
                if (count == OverlapBuffer.Length)
                {
                    JacketLooterPlugin.Debug("Neighbour search filled its buffer; some jackets may be missed.");
                }

                for (int i = 0; i < count; i++)
                {
                    LootableContainer container = OverlapBuffer[i].GetComponentInParent<LootableContainer>();
                    if (container == null || seen.Contains(container) || !IsJacket(container) || !IsUsable(container))
                    {
                        continue;
                    }
                    // The overlap takes any collider reaching into the sphere; the distance is
                    // between centres, the way the radius setting describes it.
                    if (UMath.SqrMagnitude(UMath.Sub(Centre(container), centre)) > radius * radius)
                    {
                        continue;
                    }
                    seen.Add(container);
                    if (!NothingBetween(current, container))
                    {
                        JacketLooterPlugin.Debug("Left out " + Describe(container) + ": something is between it and " + Describe(current) + ".");
                        continue;
                    }
                    group.Add(container);
                    queue.Enqueue(container);
                }
            }

            Vector3 origin = Centre(opened);
            return group
                .Take(1)
                .Concat(group.Skip(1).OrderBy(j => UMath.SqrMagnitude(UMath.Sub(Centre(j), origin))))
                .Take(maxJackets)
                .ToList();
        }

        /// <summary>
        /// The jackets in the order the player sees them, left to right, so the panel matches the
        /// wall. Measured along the camera's right; falls back to the order given without a camera.
        /// </summary>
        public static List<LootableContainer> LeftToRight(List<LootableContainer> jackets)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return jackets;
            }
            Vector3 right = camera.transform.right;
            return jackets.OrderBy(j => UMath.Dot(Centre(j), right)).ToList();
        }

        private static bool NothingBetween(LootableContainer a, LootableContainer b)
        {
            Vector3 from = Centre(a);
            Vector3 to = Centre(b);
            Vector3 direction = UMath.Sub(to, from);
            float distance = UMath.Magnitude(direction);
            if (distance < 0.001f)
            {
                return true;
            }

            Transform rootA = ModelRoot(a);
            Transform rootB = ModelRoot(b);
            int count = Physics.RaycastNonAlloc(
                from, UMath.Div(direction, distance), RayBuffer, distance,
                LayersMaskController.HighPolyWithTerrainMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = RayBuffer[i].transform;
                if (!hit.IsChildOf(rootA) && !hit.IsChildOf(rootB))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The jacket's model, <c>jacket_0N</c>: the lootable object's parent, which also holds the
        /// meshes a ray between two jackets would clip.
        /// </summary>
        private static Transform ModelRoot(LootableContainer jacket)
        {
            return jacket.transform.parent != null ? jacket.transform.parent : jacket.transform;
        }

        public static Vector3 Centre(LootableContainer jacket)
        {
            Collider collider = jacket.GetComponent<Collider>();
            if (collider != null && collider.enabled)
            {
                return UMath.Center(collider.bounds);
            }
            return jacket.transform.position;
        }

        public static string Describe(LootableContainer jacket)
        {
            return jacket.name + " (" + jacket.Id + ") at " + Centre(jacket).ToString("F2");
        }
    }
}
