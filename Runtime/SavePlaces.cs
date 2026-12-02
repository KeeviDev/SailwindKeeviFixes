using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>Describes, in the player's words, where something in a save was, as the game is now.</summary>
    internal static class SavePlaces
    {
        private const float NearPortDistance = 2000f;
        private const float MetresPerDegree = 9000f;
        private const float EquatorOffset = 36f;

        private static readonly Regex LeadingIndex = new Regex(@"^\d+\s*");

        /// <summary>
        /// Returns where <paramref name="item"/> was, leaving out the crate it was in, naming its boat or house from
        /// <paramref name="removedObjects"/> when that was removed too.
        /// </summary>
        public static string Of(SavedItem item, IList<RemovedObject> removedObjects)
        {
            switch (item.Place)
            {
                case SavedItemPlace.Inventory:
                    return "In the inventory";
                case SavedItemPlace.Object:
                    return InObject(item.ParentObject, removedObjects);
                default:
                    return Near(item.Position);
            }
        }

        /// <summary>
        /// Returns the port nearest to <paramref name="savedPosition"/>, a position as the save stores it, as a place,
        /// or its latitude and longitude when no port is near.
        /// </summary>
        public static string Near(Vector3 savedPosition)
        {
            string port = NearestPort(savedPosition);
            return port != null ? "Near " + port : "At " + Coordinates(savedPosition);
        }

        /// <summary>
        /// Returns the port nearest to <paramref name="savedPosition"/>, a position as the save stores it, as a place,
        /// or the sea when no port is near.
        /// </summary>
        public static string NearOrAtSea(Vector3 savedPosition)
        {
            string port = NearestPort(savedPosition);
            return port != null ? "Near " + port : "At sea";
        }

        private static string NearestPort(Vector3 savedPosition)
        {
            Vector3 offset = Offset();
            Port nearest = null;
            float nearestDistance = NearPortDistance;
            if (Port.ports != null)
            {
                foreach (Port port in Port.ports)
                {
                    if (port == null)
                        continue;

                    Vector3 apart = port.transform.position - offset - savedPosition;
                    float distance = new Vector2(apart.x, apart.z).magnitude;
                    if (distance < nearestDistance)
                    {
                        nearest = port;
                        nearestDistance = distance;
                    }
                }
            }

            return nearest != null && !string.IsNullOrEmpty(nearest.GetPortName()) ? nearest.GetPortName() : null;
        }

        /// <summary>
        /// Returns the boat or house <paramref name="owner"/> as a place in the player's words, such as "aboard the
        /// dhow large".
        /// </summary>
        public static string PlayerPlace(SaveableObject owner)
        {
            if (owner == null)
                return "aboard a boat";

            if (ModOrigins.IsBoat(owner))
                return "aboard the " + ModOrigins.ObjectName(owner.name);

            if (owner.GetComponent<PurchasableBoat>() != null)
                return "in the house " + LowerFirst(NearOrAtSea(owner.transform.position - Offset()));

            return "in the " + ModOrigins.ObjectName(owner.name);
        }

        /// <summary>Returns "owned" when the player had bought a boat, and "not owned" otherwise.</summary>
        public static string Ownership(bool owned)
        {
            return owned ? "owned" : "not owned";
        }

        /// <summary>
        /// Returns the name players see for the item with prefab index <paramref name="prefabIndex"/>, or the name of
        /// its prefab without the index when it has none.
        /// </summary>
        /// <returns>The name, or null when the game has no such item.</returns>
        public static string ItemName(int prefabIndex)
        {
            GameObject[] prefabs = PrefabsDirectory.instance.directory;
            GameObject prefab = prefabIndex >= 0 && prefabIndex < prefabs.Length ? prefabs[prefabIndex] : null;
            if (prefab == null)
                return null;

            ShipItem item = prefab.GetComponent<ShipItem>();
            if (item != null && !string.IsNullOrEmpty(item.name))
                return item.name;

            string name = LeadingIndex.Replace(prefab.name, string.Empty).Trim();
            return name.Length > 0 ? name : "item #" + prefabIndex;
        }

        private static string InObject(int sceneIndex, IList<RemovedObject> removedObjects)
        {
            SaveableObject[] objects = SaveLoadManager.instance.GetCurrentObjects();
            SaveableObject owner = sceneIndex >= 0 && sceneIndex < objects.Length ? objects[sceneIndex] : null;
            if (owner == null)
                return InRemovedObject(sceneIndex, removedObjects);

            if (ModOrigins.IsBoat(owner))
            {
                return string.Format(
                    "Aboard the {0} ({1}, save index {2})",
                    ModOrigins.ObjectName(owner.name),
                    Ownership(owner.extraSetting),
                    sceneIndex);
            }

            if (owner.GetComponent<PurchasableBoat>() != null)
            {
                return string.Format(
                    "In the house {0} (save index {1})",
                    LowerFirst(Near(owner.transform.position - Offset())),
                    sceneIndex);
            }

            return string.Format("In the {0} (save index {1})", ModOrigins.ObjectName(owner.name), sceneIndex);
        }

        private static string InRemovedObject(int sceneIndex, IList<RemovedObject> removedObjects)
        {
            RemovedObject removed = removedObjects.FirstOrDefault(candidate => candidate.SaveIndex == sceneIndex);
            if (removed == null)
                return string.Format("In a saved object missing from the save (save index {0})", sceneIndex);

            if (removed.Origin == null)
                return string.Format("In a removed saved object (save index {0})", sceneIndex);

            return string.Format(
                "In the removed {0} from {1} (save index {2})",
                removed.Origin.Name,
                removed.Origin.Mod,
                sceneIndex);
        }

        private static Vector3 Offset()
        {
            FloatingOriginManager origin = FloatingOriginManager.instance;
            return origin != null ? origin.outCurrentOffset : Vector3.zero;
        }

        private static string LowerFirst(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);
        }

        private static string Coordinates(Vector3 savedPosition)
        {
            float latitude = savedPosition.z / MetresPerDegree + EquatorOffset;
            float longitude = savedPosition.x / MetresPerDegree;
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:F1}°{1} {2:F1}°{3}",
                Mathf.Abs(latitude),
                latitude >= 0f ? "N" : "S",
                Mathf.Abs(longitude),
                longitude >= 0f ? "E" : "W");
        }
    }
}
