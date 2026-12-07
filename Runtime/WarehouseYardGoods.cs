using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Keeps which warehouse yard each sold good is in, tells whether a good is inside a yard, and, while
    /// <see cref="ModConfig.FixWarehouseYard"/> is on, takes a good out of its yard when it goes into the cart, as
    /// leaving the yard's trigger would.
    /// </summary>
    internal static class WarehouseYardGoods
    {
        private static readonly MethodInfo TriggerExit = AccessTools.Method(
            typeof(IslandMarketWarehouseArea),
            "OnTriggerExit",
            new[] { typeof(Collider) });

        private static readonly Dictionary<Good, IslandMarketWarehouseArea> YardOf =
            new Dictionary<Good, IslandMarketWarehouseArea>();

        private static readonly List<Good> Forgotten = new List<Good>();

        private static Action<IslandMarketWarehouseArea, Collider> leaveTrigger;

        /// <summary>Gets whether the game has the yard trigger exit this class relies on.</summary>
        public static bool IsSupported
        {
            get { return TriggerExit != null; }
        }

        /// <summary>Gets the yard trigger exit, including the patches applied to it.</summary>
        private static Action<IslandMarketWarehouseArea, Collider> LeaveTrigger
        {
            get
            {
                if (leaveTrigger == null)
                    leaveTrigger = AccessTools.MethodDelegate<Action<IslandMarketWarehouseArea, Collider>>(TriggerExit);

                return leaveTrigger;
            }
        }

        /// <summary>
        /// Remembers that the sold good of <paramref name="other"/> is now in <paramref name="yard"/>.
        /// </summary>
        public static void OnEnteredYard(IslandMarketWarehouseArea yard, Collider other)
        {
            if (!FixGuard.IsOn(ModConfig.FixWarehouseYard))
                return;

            Good good = GoodOf(other);
            if (good == null || !IsSold(good))
                return;

            ForgetDestroyed();
            YardOf[good] = yard;
        }

        /// <summary>Forgets that the good of <paramref name="other"/> is in <paramref name="yard"/>.</summary>
        public static void OnLeftYard(IslandMarketWarehouseArea yard, Collider other)
        {
            Good good = GoodOf(other);
            IslandMarketWarehouseArea current;
            if (good != null && YardOf.TryGetValue(good, out current) && current == yard)
                YardOf.Remove(good);
        }

        /// <summary>
        /// Forgets the yard <paramref name="item"/> is in once the cart has switched its collider off and, while the
        /// fix is on, runs that yard's trigger exit for it.
        /// </summary>
        public static void OnEnteredCart(ShipItem item)
        {
            Good good = item.GetComponent<Good>();
            IslandMarketWarehouseArea yard;
            if (good == null || !YardOf.TryGetValue(good, out yard))
                return;

            Collider collider = good.GetComponent<Collider>();
            if (collider == null || collider.enabled)
                return;

            YardOf.Remove(good);
            if (yard != null && FixGuard.IsOn(ModConfig.FixWarehouseYard))
                Leave(yard, good, collider);
        }

        /// <summary>
        /// Returns whether the collider of <paramref name="good"/> overlaps the trigger of <paramref name="yard"/>;
        /// false when either has none.
        /// </summary>
        public static bool IsInYard(IslandMarketWarehouseArea yard, Good good)
        {
            Collider area = TriggerOf(yard);
            Collider body = good.GetComponent<Collider>();
            if (area == null || body == null)
                return false;

            Transform areaTransform = area.transform;
            Transform bodyTransform = body.transform;
            return Physics.ComputePenetration(
                area,
                areaTransform.position,
                areaTransform.rotation,
                body,
                bodyTransform.position,
                bodyTransform.rotation,
                out _,
                out _);
        }

        private static Collider TriggerOf(IslandMarketWarehouseArea yard)
        {
            foreach (Collider collider in yard.GetComponents<Collider>())
            {
                if (collider.isTrigger)
                    return collider;
            }

            return null;
        }

        private static Good GoodOf(Collider collider)
        {
            return collider != null ? collider.GetComponent<Good>() : null;
        }

        private static bool IsSold(Good good)
        {
            ShipItem item = good.GetComponent<ShipItem>();
            return item != null && item.sold;
        }

        /// <summary>Forgets the destroyed goods and the goods of destroyed yards.</summary>
        private static void ForgetDestroyed()
        {
            foreach (KeyValuePair<Good, IslandMarketWarehouseArea> entry in YardOf)
            {
                if (entry.Key == null || entry.Value == null)
                    Forgotten.Add(entry.Key);
            }

            foreach (Good good in Forgotten)
                YardOf.Remove(good);

            Forgotten.Clear();
        }

        /// <summary>
        /// Runs the trigger exit of <paramref name="yard"/> for the <paramref name="collider"/> of
        /// <paramref name="good"/>, and logs a warning instead of throwing when it fails.
        /// </summary>
        private static void Leave(IslandMarketWarehouseArea yard, Good good, Collider collider)
        {
            string goodName = good.name;
            string yardName = yard.name;
            try
            {
                LeaveTrigger(yard, collider);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning(string.Format(
                    "Taking {0} out of the warehouse yard of {1} failed: {2}",
                    goodName,
                    yardName,
                    ex));
            }
        }
    }
}
