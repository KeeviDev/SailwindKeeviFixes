using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Replaces controls hints the game writes while the player holds an item with the action the keys really do,
    /// only where the text is still exactly the game's for the game class involved.
    /// </summary>
    internal static class HeldItemHints
    {
        private const string PickUpLine = "pick up\n";

        private const string OpenLine = "open";

        private const string PlaceItemText = "place item\n";

        private const string FillText = "fill\n";

        private const string AddFoodText = "add food\n";

        private const string HangText = "hang\n";

        private const string AddOilText = "add oil\n";

        private const string ReplaceCandleText = "replace candle\n";

        private const string UseLine = "use";

        private const string PutBackAndBuyText = "put back\nbuy for ";

        private const string AltActivateMethod = "OnAltActivate";

        private static readonly AccessTools.FieldRef<LookUI, GoPointer> Pointer = FindField<LookUI, GoPointer>("pointer");

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> ControlsText =
            FindField<LookUI, TextMesh>("controlsText");

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> PickupKeyText =
            FindField<LookUI, TextMesh>("textLicon");

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> UseKeyText =
            FindField<LookUI, TextMesh>("textRIcon");

        private static readonly AccessTools.FieldRef<ShipItem, ShopArea> Shop = FindField<ShipItem, ShopArea>("shopArea");

        private static readonly AccessTools.FieldRef<ShipItemLampHook, bool> HookOccupied =
            FindField<ShipItemLampHook, bool>("occupied");

        private static readonly Action<LookUI> ShowPickupKey = FindKeyMethod("ShowLicon");

        private static readonly Action<LookUI> ShowUseKey = FindKeyMethod("ShowRicon");

        private static readonly Dictionary<Type, bool> UseKeyBuysByType = new Dictionary<Type, bool>();

        /// <summary>Gets whether the game has the look text and item members this class reads and writes.</summary>
        public static bool IsSupported
        {
            get
            {
                return Pointer != null && ControlsText != null && PickupKeyText != null && UseKeyText != null
                    && Shop != null && HookOccupied != null && ShowPickupKey != null && ShowUseKey != null;
            }
        }

        /// <summary>
        /// Corrects the controls text <paramref name="lookUI"/> shows for <paramref name="button"/> while the player
        /// holds an item, and the key icons with it.
        /// </summary>
        public static void MatchLookText(LookUI lookUI, GoPointerButton button)
        {
            if (!Settings.controlsTextEnabled || button == null)
                return;

            GoPointer pointer = Pointer(lookUI);
            ShipItem heldItem = pointer != null ? pointer.GetHeldItem() as ShipItem : null;
            TextMesh controlsText = ControlsText(lookUI);
            if (heldItem == null || !heldItem.sold || controlsText == null)
                return;

            string hint = LookHint(button, heldItem, controlsText.text);
            if (hint == null)
                return;

            controlsText.text = hint;
            ShowKeys(lookUI, hint);
        }

        /// <summary>
        /// Shows the pickup key's "put back" and the use key's "buy for" and the price in the hold text of an unsold
        /// <paramref name="item"/> whose use key buys it, when <paramref name="lookUI"/> still shows the game's text for
        /// it.
        /// </summary>
        public static void MatchHoldText(LookUI lookUI, PickupableItem item)
        {
            var shopItem = item as ShipItem;
            TextMesh controlsText = ControlsText(lookUI);
            if (!Settings.controlsTextEnabled
                || shopItem == null
                || shopItem.sold
                || controlsText == null
                || controlsText.text != GameHoldText(shopItem)
                || !UseKeyBuys(shopItem))
                return;

            ShopArea shop = Shop(shopItem);
            if (shop == null || shop.GetShopkeeper() == null)
                return;

            controlsText.text = PutBackAndBuyText + shopItem.GetSellPriceString();
            ShowKeys(lookUI, controlsText.text);
        }

        private static string LookHint(GoPointerButton button, ShipItem heldItem, string text)
        {
            Type type = button.GetType();
            if (type == typeof(ShipItemCrate))
                return CrateHint((ShipItemCrate)button, heldItem, text);
            if (type == typeof(ShipItemBottle))
                return BottleHint((ShipItemBottle)button, heldItem, text);
            if (type == typeof(ShipItemSoup))
                return PotHint((ShipItemSoup)button, heldItem, text);
            if (type == typeof(ShipItemLampHook))
                return HookHint((ShipItemLampHook)button, heldItem, text);
            if (type == typeof(ShipItemTea))
                return TeaHint((ShipItemTea)button, heldItem, text);
            if (type == typeof(ShipItemLight))
                return LanternHint((ShipItemLight)button, heldItem, text);

            return null;
        }

        private static string CrateHint(ShipItemCrate crate, ShipItem heldItem, string text)
        {
            if (!crate.sold || !crate.allowPlacingItems || heldItem.big || text != GameCrateText(crate))
                return null;

            return PlaceItemText;
        }

        private static string GameCrateText(ShipItemCrate crate)
        {
            if (crate.amount <= 0f)
                return crate.nailed ? "\n" + OpenLine : PickUpLine + OpenLine;

            return (crate.nailed ? string.Empty : PickUpLine) + (IsMissionGood(crate) ? string.Empty : OpenLine);
        }

        private static string BottleHint(ShipItemBottle bottle, ShipItem heldItem, string text)
        {
            if (!bottle.sold || heldItem.big || text != GameBottleText(bottle))
                return null;

            if (heldItem.GetComponent<ShipItemSoup>() != null && bottle.amount == 1f)
                return bottle.health > 0f && !IsMissionGood(bottle) ? FillText : null;

            if (heldItem.GetComponent<ShipItemKettle>() != null && bottle.GetCapacity() <= 3f)
                return null;

            return bottle.allowPlacingItems ? PlaceItemText : null;
        }

        private static string GameBottleText(ShipItemBottle bottle)
        {
            if (!bottle.nailed)
                return PickUpLine;

            return FixGuard.IsOn(ModConfig.FixLeftoverControlsHint) ? string.Empty : null;
        }

        private static string PotHint(ShipItemSoup pot, ShipItem heldItem, string text)
        {
            if (!pot.sold || text != PickUpLine)
                return null;

            ShipItemBottle bottle = heldItem.GetComponent<ShipItemBottle>();
            if (bottle != null && bottle.amount == 1f && bottle.health > 0f)
                return FillText;

            return heldItem.GetComponent<ShipItemFood>() != null ? AddFoodText : null;
        }

        private static string HookHint(ShipItemLampHook hook, ShipItem heldItem, string text)
        {
            if (text != PickUpLine || HookOccupied(hook) || heldItem.GetComponent<HangableItem>() == null)
                return null;

            return HangText;
        }

        private static string TeaHint(ShipItemTea tea, ShipItem heldItem, string text)
        {
            string gameText = tea.allowPlacingItems ? PlaceItemText : PickUpLine;
            if (!tea.sold || text != gameText || IsMissionGood(tea) || heldItem.GetComponent<ShipItemKettle>() == null)
                return null;

            return FillText;
        }

        private static string LanternHint(ShipItemLight lantern, ShipItem heldItem, string text)
        {
            if (!lantern.sold || heldItem.GetComponent<ShipItemLanternFuel>() == null)
                return null;

            if (text == AddOilText + UseLine)
                return AddOilText;
            if (text == ReplaceCandleText + UseLine)
                return ReplaceCandleText;

            return text == "\n" + UseLine ? string.Empty : null;
        }

        private static string GameHoldText(ShipItem item)
        {
            return item.GetComponent<ShipItemBroom>() != null ? UseLine : string.Empty;
        }

        private static bool UseKeyBuys(ShipItem item)
        {
            Type type = item.GetType();
            bool buys;
            if (!UseKeyBuysByType.TryGetValue(type, out buys))
            {
                buys = IsGameMethod(type, Type.EmptyTypes) && IsGameMethod(type, new[] { typeof(GoPointer) });
                UseKeyBuysByType[type] = buys;
            }

            return buys;
        }

        private static bool IsGameMethod(Type type, Type[] parameters)
        {
            MethodInfo method = type.GetMethod(
                AltActivateMethod,
                BindingFlags.Public | BindingFlags.Instance,
                null,
                parameters,
                null);
            return method != null && method.DeclaringType.Assembly == typeof(ShipItem).Assembly;
        }

        private static bool IsMissionGood(Component item)
        {
            Good good = item.GetComponent<Good>();
            return good != null && good.GetMissionIndex() > -1;
        }

        private static void ShowKeys(LookUI lookUI, string text)
        {
            int lineBreak = text.IndexOf('\n');
            bool pickupLine = (lineBreak >= 0 ? lineBreak : text.Length) > 0;
            bool useLine = lineBreak >= 0 && lineBreak < text.Length - 1;
            ShowKey(lookUI, pickupLine, ShowPickupKey, PickupKeyText);
            ShowKey(lookUI, useLine, ShowUseKey, UseKeyText);
        }

        private static void ShowKey(
            LookUI lookUI,
            bool show,
            Action<LookUI> showKey,
            AccessTools.FieldRef<LookUI, TextMesh> keyText)
        {
            if (show)
                showKey(lookUI);
            else if (keyText(lookUI) != null)
                keyText(lookUI).gameObject.SetActive(false);
        }

        private static AccessTools.FieldRef<TOwner, T> FindField<TOwner, T>(string name)
        {
            FieldInfo field = AccessTools.Field(typeof(TOwner), name);
            return field != null && field.FieldType == typeof(T) ? AccessTools.FieldRefAccess<TOwner, T>(field) : null;
        }

        private static Action<LookUI> FindKeyMethod(string name)
        {
            MethodInfo method = AccessTools.Method(typeof(LookUI), name, Type.EmptyTypes);
            return method != null ? AccessTools.MethodDelegate<Action<LookUI>>(method) : null;
        }
    }
}
