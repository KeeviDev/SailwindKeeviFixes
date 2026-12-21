using BepInEx.Configuration;

namespace KeeviFixes.Configuration
{
    /// <summary>Holds the mod's settings. <see cref="Bind"/> must run before any setting is read.</summary>
    internal static class ModConfig
    {
        private const string AllItemsSection = "All Items";
        private const string BigItemsSection = "Big Items";
        private const string BoatsSection = "Boats";
        private const string CratesSection = "Crates";
        private const string CuttingSection = "Cutting and Chopping";
        private const string FishingSection = "Fishing";
        private const string FurnitureSection = "Furniture";
        private const string HooksSection = "Hooks";
        private const string InterfaceSection = "Interface";
        private const string LegacyKnivesSection = "Knives";
        private const string MapsSection = "Maps";
        private const string SavingAndLoadingSection = "Saving and Loading";
        private const string SmallItemsSection = "Small Items";
        private const string SoundSection = "Sound";
        private const string TradeSection = "Trade";
        private const string WallAttachmentSection = "Wall Attachment";

        public static ConfigEntry<AimingFixMode> FixAimingOnMovingBoats { get; private set; }

        public static ConfigEntry<bool> FixDroppingAfterPickup { get; private set; }

        public static ConfigEntry<bool> FixDroppingInMenus { get; private set; }

        public static ConfigEntry<bool> FixDroppingWhileInteracting { get; private set; }

        public static ConfigEntry<bool> FixReachingThroughWalls { get; private set; }

        public static ConfigEntry<bool> FixThrowing { get; private set; }

        public static ConfigEntry<bool> FixBarrelsAfterDrinking { get; private set; }

        public static ConfigEntry<bool> FixBarrelsFromTheCart { get; private set; }

        public static ConfigEntry<bool> FixCarriedItemsVanishing { get; private set; }

        public static ConfigEntry<bool> FixRotationCenter { get; private set; }

        public static ConfigEntry<bool> FixBilgePumpHandle { get; private set; }

        public static ConfigEntry<bool> FixMoorings { get; private set; }

        public static ConfigEntry<bool> FixMooringLineLength { get; private set; }

        public static ConfigEntry<bool> FixItemsFallingOutOfCrates { get; private set; }

        public static ConfigEntry<bool> FixStovesTakingCrateItems { get; private set; }

        public static ConfigEntry<bool> FixFishingRodsTurning { get; private set; }

        public static ConfigEntry<bool> FixChartingKitPlacement { get; private set; }

        public static ConfigEntry<bool> FixPlacementJitter { get; private set; }

        public static ConfigEntry<bool> FixReachingBehindFurniture { get; private set; }

        public static ConfigEntry<bool> FixHungItemFacing { get; private set; }

        public static ConfigEntry<bool> FixHungItemsFalling { get; private set; }

        public static ConfigEntry<bool> FixStovesTakingHungItems { get; private set; }

        public static ConfigEntry<bool> FixFocusClick { get; private set; }

        public static ConfigEntry<bool> FixHeldItemTurningInMenus { get; private set; }

        public static ConfigEntry<bool> FixHeldItemHints { get; private set; }

        public static ConfigEntry<bool> FixLeftoverControlsHint { get; private set; }

        public static ConfigEntry<bool> FixStuckClicks { get; private set; }

        public static ConfigEntry<bool> FixBoatShaking { get; private set; }

        public static ConfigEntry<bool> FixPiecePlacement { get; private set; }

        public static ConfigEntry<bool> FixMapDrawingsDisappearing { get; private set; }

        public static ConfigEntry<bool> FixFailedLoads { get; private set; }

        public static ConfigEntry<bool> FixFailedSaves { get; private set; }

        public static ConfigEntry<bool> FixMenuIslandsStayingLoaded { get; private set; }

        public static ConfigEntry<bool> SkipRepairDialog { get; private set; }

        public static ConfigEntry<bool> FixInventoryItemsVanishing { get; private set; }

        public static ConfigEntry<bool> FixSmokeOnItemSpawn { get; private set; }

        public static ConfigEntry<bool> FixTradeBookTrading { get; private set; }

        public static ConfigEntry<bool> FixWarehouseYard { get; private set; }

        public static ConfigEntry<bool> FixBlockedAttachment { get; private set; }

        public static ConfigEntry<bool> FixPreviewMismatch { get; private set; }

        public static void Bind(ConfigFile config)
        {
            BindAllItems(config);
            BindBigItems(config);
            BindBoats(config);
            BindCrates(config);
            BindCuttingAndChopping(config);
            BindFishing(config);
            BindFurniture(config);
            BindHooks(config);
            BindInterface(config);
            BindMaps(config);
            BindSavingAndLoading(config);
            BindSmallItems(config);
            RemoveSound(config);
            BindTrade(config);
            BindWallAttachment(config);
            KeepFurnitureReachDependentOnCrateFix();
        }

        private static void BindAllItems(ConfigFile config)
        {
            FixAimingOnMovingBoats = config.Bind(
                AllItemsSection,
                "Fix aiming on moving boats",
                AimingFixMode.RayCorrection,
                new ConfigDescription(
                    "Fixes the look ray missing the item you look at on a moving boat, or picking the item next to " +
                    "it. If aiming still misses with \"Ray correction\", try \"Body correction\", which costs a " +
                    "little more performance."));

            FixDroppingAfterPickup = config.Bind(
                AllItemsSection,
                "Fix dropping after pickup",
                true,
                new ConfigDescription(
                    "Fixes being unable to drop or throw an item you picked up in front of another one."));

            FixDroppingInMenus = config.Bind(
                AllItemsSection,
                "Fix dropping in menus",
                true,
                new ConfigDescription(
                    "Fixes the item you hold falling when you click a button in a menu, e.g. the inventory or the " +
                    "trade book."));

            FixDroppingWhileInteracting = config.Bind(
                AllItemsSection,
                "Fix dropping while interacting",
                true,
                new ConfigDescription(
                    "Fixes dropping the item you hold when an interaction ends, such as climbing a ladder onto a " +
                    "boat or using other items and buttons."));

            FixReachingThroughWalls = config.Bind(
                AllItemsSection,
                "Fix reaching through walls",
                true,
                new ConfigDescription("Fixes picking up and using items through walls, floors and ceilings on boats."));

            FixThrowing = config.Bind(
                AllItemsSection,
                "Fix throwing",
                true,
                new ConfigDescription(
                    "Fixes the throw button not throwing the item you hold while you look at something you can use."));
            LegacyConfig.CarryOver(config, new ConfigDefinition(WallAttachmentSection, "Fix throwing"), FixThrowing);
        }

        private static void BindBigItems(ConfigFile config)
        {
            FixBarrelsAfterDrinking = config.Bind(
                BigItemsSection,
                "Fix barrels after drinking",
                true,
                new ConfigDescription(
                    "Fixes barrels being held like small items after you drink from them."));

            FixBarrelsFromTheCart = config.Bind(
                BigItemsSection,
                "Fix barrels from the cart",
                true,
                new ConfigDescription(
                    "Fixes barrels taken from the cart, or right-clicked before you pick them up, being held like " +
                    "small items."));

            FixCarriedItemsVanishing = config.Bind(
                BigItemsSection,
                "Fix carried items vanishing",
                true,
                new ConfigDescription(
                    "Fixes big items that may vanish in some cases while you carry them. Requires a game restart."));

            FixRotationCenter = config.Bind(
                BigItemsSection,
                "Fix rotation center",
                true,
                new ConfigDescription(
                    "Fixes the rotation point of big items: crates, barrels, furniture and other big items turn " +
                    "around their middle when you rotate them, instead of swinging around a point at their base " +
                    "or edge, and their name and controls hint show at their middle."));
        }

        private static void BindBoats(ConfigFile config)
        {
            FixBilgePumpHandle = config.Bind(
                BoatsSection,
                "Fix bilge pump handle",
                true,
                new ConfigDescription("Fixes the bilge pump handle breaking when you pause while holding it."));

            FixMoorings = config.Bind(
                BoatsSection,
                "Fix moorings",
                true,
                new ConfigDescription(
                    "Fixes mooring lines that don't hold the boat, are tied underground or disappear."));
            LegacyConfig.CarryOver(
                config,
                new ConfigDefinition(BoatsSection, "Fix moored boats coming loose"),
                FixMoorings);

            FixMooringLineLength = config.Bind(
                BoatsSection,
                "Fix mooring line length",
                true,
                new ConfigDescription(
                    "Fixes mooring lines changing the length you gave them after loading a save, pausing or coming " +
                    "back to the boat."));
        }

        private static void BindCrates(ConfigFile config)
        {
            FixItemsFallingOutOfCrates = config.Bind(
                CratesSection,
                "Fix items falling out of crates",
                true,
                new ConfigDescription(
                    "Fixes items stored in a crate or other storage ending up outside it or missing from it after " +
                    "loading a save or coming back to your boat."));

            LegacyConfig.Remove(config, new ConfigDefinition(CratesSection, "Fix reaching into crates"));

            FixStovesTakingCrateItems = config.Bind(
                CratesSection,
                "Fix stoves taking crate items",
                true,
                new ConfigDescription(
                    "Fixes food and firewood in an open crate being pulled into a nearby stove or smoker."));
        }

        private static void BindCuttingAndChopping(ConfigFile config)
        {
            FixBoatShaking = config.Bind(
                CuttingSection,
                "Fix boat shaking",
                true,
                new ConfigDescription(
                    "Fixes the boat shaking with a thud when you chop a shelf or a drying rack lying on it."));
            LegacyConfig.CarryOver(
                config,
                new ConfigDefinition(LegacyKnivesSection, "Fix boat shaking when cutting"),
                FixBoatShaking);

            FixPiecePlacement = config.Bind(
                CuttingSection,
                "Fix piece placement",
                true,
                new ConfigDescription(
                    "Fixes the pieces of a cut or chopped item flying apart or falling through the deck."));
            LegacyConfig.CarryOver(
                config,
                new ConfigDefinition(LegacyKnivesSection, "Fix cut piece placement"),
                FixPiecePlacement);
        }

        private static void BindFishing(ConfigFile config)
        {
            FixFishingRodsTurning = config.Bind(
                FishingSection,
                "Fix fishing rods turning",
                true,
                new ConfigDescription(
                    "Fixes fishing rods on hooks or lying around turning out of place when a fish bites."));
        }

        private static void BindFurniture(ConfigFile config)
        {
            FixChartingKitPlacement = config.Bind(
                FurnitureSection,
                "Fix charting kit placement",
                true,
                new ConfigDescription("Fixes being unable to put the charting kit on tables and other furniture."));

            FixPlacementJitter = config.Bind(
                FurnitureSection,
                "Fix placement jitter",
                true,
                new ConfigDescription(
                    "Fixes the look ray hitting the parts of the item you hold, which makes the item jitter when " +
                    "you place it on furniture and blocks what you look at behind it."));

            FixReachingBehindFurniture = config.Bind(
                FurnitureSection,
                "Fix reaching behind furniture",
                true,
                new ConfigDescription(
                    "Lets you pick up small items behind or under nailed furniture, such as a cup that fell behind a " +
                    "table or under a bed. Needs \"Fix items falling out of crates\" turned on."));
        }

        private static void BindHooks(ConfigFile config)
        {
            FixHungItemFacing = config.Bind(
                HooksSection,
                "Fix hung item facing",
                true,
                new ConfigDescription("Fixes items hung on hooks slowly turning around when the boat rocks in waves."));

            FixHungItemsFalling = config.Bind(
                HooksSection,
                "Fix hung items falling",
                true,
                new ConfigDescription(
                    "Fixes items falling off hooks after loading a save or coming back to your boat."));

            FixStovesTakingHungItems = config.Bind(
                HooksSection,
                "Fix stoves taking hung items",
                true,
                new ConfigDescription(
                    "Fixes pots, kettles and other items hung above a stove or smoker being pulled into it while " +
                    "you sleep."));
        }

        private static void BindInterface(ConfigFile config)
        {
            FixFocusClick = config.Bind(
                InterfaceSection,
                "Fix focus click",
                true,
                new ConfigDescription(
                    "Fixes the click that switches to the game window acting in game, such as dropping the item you " +
                    "hold."));

            FixHeldItemTurningInMenus = config.Bind(
                InterfaceSection,
                "Fix held item turning in menus",
                true,
                new ConfigDescription(
                    "Fixes the scroll wheel turning or moving the item you hold while you are in a menu or the map " +
                    "view."));

            FixHeldItemHints = config.Bind(
                InterfaceSection,
                "Fix held item hints",
                true,
                new ConfigDescription(
                    "Fixes controls hints that name the wrong action while you hold an item, such as pick up and " +
                    "open on a crate."));

            FixLeftoverControlsHint = config.Bind(
                InterfaceSection,
                "Fix leftover controls hint",
                true,
                new ConfigDescription(
                    "Fixes the controls hint of the item you hold, or of the last thing you looked at, showing on a " +
                    "ladder, door or anything else you look at."));

            FixStuckClicks = config.Bind(
                InterfaceSection,
                "Fix stuck clicks",
                true,
                new ConfigDescription(
                    "Fixes the map staying selected after charting, and other items and buttons staying selected " +
                    "after menus, such as a winch after a pause."));
        }

        private static void BindMaps(ConfigFile config)
        {
            FixMapDrawingsDisappearing = config.Bind(
                MapsSection,
                "Fix map drawings disappearing",
                true,
                new ConfigDescription("Fixes drawings disappearing from maps."));
        }

        private static void BindSavingAndLoading(ConfigFile config)
        {
            FixFailedLoads = config.Bind(
                SavingAndLoadingSection,
                "Fix failed loads",
                true,
                new ConfigDescription(
                    "Fixes loading getting stuck or duplicating items when something in the save can't be loaded."));
            LegacyConfig.CarryOver(
                config,
                new ConfigDefinition(SavingAndLoadingSection, "Fix failed saves and loads"),
                FixFailedLoads);

            FixFailedSaves = config.Bind(
                SavingAndLoadingSection,
                "Fix failed saves",
                true,
                new ConfigDescription("Fixes saving silently stopping when an item can't be saved."));

            FixMenuIslandsStayingLoaded = config.Bind(
                SavingAndLoadingSection,
                "Fix menu islands staying loaded",
                true,
                new ConfigDescription(
                    "Fixes the islands shown in the main menu staying loaded while a save loads: unloading them " +
                    "early lightens the end of loading and removes sounds you can't hear."));

            SkipRepairDialog = config.Bind(
                SavingAndLoadingSection,
                "Skip repair dialog",
                false,
                new ConfigDescription(
                    "Turns off the warning dialog about broken data removed from the save, and shows only a " +
                    "notification of what was removed. Needs \"Fix failed loads\" turned on."));
        }

        private static void BindSmallItems(ConfigFile config)
        {
            FixInventoryItemsVanishing = config.Bind(
                SmallItemsSection,
                "Fix inventory items vanishing",
                true,
                new ConfigDescription(
                    "Fixes items in your inventory vanishing when you sail away from an island where you picked " +
                    "them up."));

            FixSmokeOnItemSpawn = config.Bind(
                SmallItemsSection,
                "Fix smoke on item spawn",
                true,
                new ConfigDescription(
                    "Fixes food, pipes, pots and kettles giving off a puff of smoke when they appear, such as " +
                    "in shops or after loading a save."));
        }

        private static void RemoveSound(ConfigFile config)
        {
            LegacyConfig.Remove(config, new ConfigDefinition(SoundSection, "Fix sound direction"));
        }

        private static void BindTrade(ConfigFile config)
        {
            FixTradeBookTrading = config.Bind(
                TradeSection,
                "Fix trade book trading",
                true,
                new ConfigDescription(
                    "Fixes buying or selling through the trade book only changing the price at a port whose price " +
                    "data in the save is broken."));

            FixWarehouseYard = config.Bind(
                TradeSection,
                "Fix warehouse yard",
                true,
                new ConfigDescription(
                    "Fixes the trade book showing the wrong goods in the warehouse yard and failing when you " +
                    "sell them."));
        }

        private static void BindWallAttachment(ConfigFile config)
        {
            FixBlockedAttachment = config.Bind(
                WallAttachmentSection,
                "Fix blocked attachment",
                true,
                new ConfigDescription(
                    "Fixes items that attach to walls refusing to go on a free spot of a wall when the item in your " +
                    "hand touches something."));

            FixPreviewMismatch = config.Bind(
                WallAttachmentSection,
                "Fix preview mismatch",
                true,
                new ConfigDescription(
                    "Fixes the preview of items that attach to walls jittering and showing a different spot than the " +
                    "one they attach to on a moving boat."));
        }

        /// <summary>
        /// Keeps <see cref="FixReachingBehindFurniture"/> on only while <see cref="FixItemsFallingOutOfCrates"/> is
        /// on: turning the crate setting off turns the furniture setting off, and turning the furniture setting on
        /// turns the crate setting on.
        /// </summary>
        private static void KeepFurnitureReachDependentOnCrateFix()
        {
            DisableFurnitureReachWithoutCrateFix();

            FixItemsFallingOutOfCrates.SettingChanged += (sender, args) => DisableFurnitureReachWithoutCrateFix();

            FixReachingBehindFurniture.SettingChanged += (sender, args) =>
            {
                if (FixReachingBehindFurniture.Value && !FixItemsFallingOutOfCrates.Value)
                    FixItemsFallingOutOfCrates.Value = true;
            };
        }

        private static void DisableFurnitureReachWithoutCrateFix()
        {
            if (FixReachingBehindFurniture.Value && !FixItemsFallingOutOfCrates.Value)
                FixReachingBehindFurniture.Value = false;
        }
    }
}
