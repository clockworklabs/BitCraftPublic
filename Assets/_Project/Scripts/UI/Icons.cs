using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BitCraft.StaticData;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public static class BasicIcons
    {
        public const string None = "";
        public const string Placeholder = "\u0001";
        public const string KeyD = "\u0002";
        public const string KeyF = "\u0004";
        public const string KeyG = "\u0005";
        public const string KeyH = "\u0006";
        public const string KeyJ = "\u0007";
        public const string KeyN = "\u0008";
        public const string KeyW = "\u000E";
        public const string KeyX = "\u000F";
        public const string KeyZ = "\u0010";
        public const string Sickness = "\u0011";
        public const string KeyF1 = "\u0012";
        public const string Box = "\u0013";
        public const string Concussion = "\u0014";
        public const string FireProtection = "\u0015";
        public const string Fire = "\u0016";
        public const string IceProtection = "\u0017";
        public const string Ice = "\u0018";
        public const string Light = "\u0019";
        public const string TravelerBrico = "\u001b";
        public const string TravelerSvim = "\u001c";
        public const string KeyC = "\u001d";
        public const string KeyEsc = "\u001e";
        public const string KeyB = "\u001f";
        public const string KeyI = "\u0021";
        public const string KeyK = "\u0022";
        public const string KeyL = "\u0023";
        public const string KeyM = "\u0024";
        public const string KeyP = "\u0025";
        public const string KeyR = "\u0026";
        public const string KeyV = "\u0027";
        public const string KeyY = "\u0028";
        public const string Ellipsis = "\u0029";
        public const string Sleep = "\u002a";
        public const string Wave = "\u002b";
        public const string Steer = "\u002c";
        public const string Point = "\u002d";
        public const string Play = "\u002e";
        public const string Pause = "\u002f";
        public const string Cog = "\u0030";
        public const string Talk = "\u0031";
        public const string Supplies = "\u0032";
        public const string Sound = "\u0033";
        public const string Shovel = "\u0034";
        public const string Wrench = "\u0035";
        public const string Scythe = "\u0036";
        public const string RotateClockwise = "\u0037";
        public const string RotateCounterClockwise = "\u0038";
        public const string Reset = "\u0039";
        public const string SmallProfession = "\u003a";
        public const string Pickaxe = "\u003b";
        public const string Mute = "\u003c";
        public const string Move = "\u003d";
        public const string Material = "\u003e";
        public const string Infinite = "\u003f";
        public const string House = "\u0040";
        public const string Hexagon = "\u0041";
        public const string Exit = "\u0042";
        public const string Dodge = "\u0043";
        public const string Crown = "\u0044";
        public const string Climb = "\u0045";
        public const string Axe = "\u0046";
        public const string Stop = "\u0047";
        public const string Pin = "\u0048";
        public const string TravelerTwins = "\u0049";
        public const string TravelerRumbaugh = "\u004a";
        public const string HostileCreature = "\u004b";
        public const string WASD = "\u004c";
        public const string WASDUp = "\u004d";
        public const string WASDRight = "\u004e";
        public const string WASDLeft = "\u004f";
        public const string WASDDown = "\u0050";
        public const string Triangle = "\u0051";
        public const string Tetragram = "\u0052";
        public const string RuinsOpen = "\u0053";
        public const string RuinsClosed = "\u0054";
        public const string Player = "\u0055";
        public const string PlayerParty = "\u0056";
        public const string PlayerClaim = "\u0057";
        public const string Plant = "\u0058";
        public const string Pentagram = "\u0059";
        public const string NeutralCreature = "\u005a";
        public const string Monster = "\u005b";
        public const string Hexagram = "\u005c";
        public const string Gem = "\u005d";
        public const string EyeClosed = "\u005e";
        public const string Diamond = "\u005f";
        public const string Claim = "\u0060";
        public const string Armor = "\u0061";
        public const string ArrowDown = "\u0062";
        public const string ArrowLeft = "\u0063";
        public const string ArrowRight = "\u0064";
        public const string ArrowUp = "\u0065";
        public const string WeaponBroken = "\u0066";
        public const string Check = "\u0067";
        public const string ChevronDown = "\u0068";
        public const string ChevronLeft = "\u0069";
        public const string ChevronRight = "\u006a";
        public const string ChevronUp = "\u006b";
        public const string User = "\u006c";
        public const string CrossSwords = "\u006d";
        public const string Cross = "\u006e";
        public const string Cube = "\u006f";
        public const string Damage = "\u0070";
        public const string Decrease = "\u0071";
        public const string Drop = "\u0072";
        public const string Durability = "\u0073";
        public const string Teleport = "\u0074";
        public const string Exclaim = "\u0075";
        public const string Eye = "\u0076";
        public const string TravelerHiemlich = "\u0077";
        public const string Health = "\u0078";
        public const string Increase = "\u0079";
        public const string LeftClick = "\u007a";
        public const string Lock = "\u007b";
        public const string Minus = "\u007c";
        public const string Stamina = "\u007d";
        public const string Weapon = "\u007e";
        public const string ScrollWheel = "\u007f";
        public const string Pencil = "\u0080";
        public const string Plus = "\u0081";
        public const string Question = "\u0082";
        public const string Range = "\u0083";
        public const string Reticle = "\u0084";
        public const string Tool = "\u0086";
        public const string Stack = "\u0087";
        public const string Unlocked = "\u0088";
        public const string Star = "\u0089";
        public const string LargeStomach = "\u008a";
        public const string MediumStomach = "\u008b";
        public const string SmallStomach = "\u008c";
        public const string Store = "\u008d";
        public const string Swap = "\u008e";
        public const string Timer = "\u008f";
        public const string Sprint = "\u0090";
        public const string RightClick = "\u0091";
        public const string Borders = "\u0092";
        public const string KeyA = "\u0093";
        public const string Key0 = "\u0094";
        public const string Key1 = "\u0095";
        public const string Key2 = "\u0096";
        public const string Key3 = "\u0097";
        public const string Key4 = "\u0098";
        public const string Key5 = "\u0099";
        public const string Key6 = "\u009a";
        public const string Key7 = "\u009b";
        public const string Key8 = "\u009c";
        public const string Key9 = "\u009d";
        public const string KeyAlt = "\u009e";
        public const string KeyApostrophe = "\u009f";
        public const string KeyBackspace = "\u00a1";
        public const string KeyBacktick = "\u00a2";
        public const string KeyCapslock = "\u00a3";
        public const string KeyCloseBracket = "\u00a4";
        public const string KeyComma = "\u00a5";
        public const string KeyCtrl = "\u00a6";
        public const string KeyEquals = "\u00a7";
        public const string KeyTab = "\u00a8";
        public const string KeyF2 = "\u00a9";
        public const string KeyF3 = "\u00aa";
        public const string KeyF4 = "\u00ab";
        public const string KeyF5 = "\u00ac";
        public const string KeyF7 = "\u00ae";
        public const string KeyF8 = "\u00af";
        public const string KeyF9 = "\u00b0";
        public const string KeyF10 = "\u00b1";
        public const string KeyF11 = "\u00b2";
        public const string KeyF12 = "\u00b3";
        public const string KeyForwardSlash = "\u00b4";
        public const string KeyMinus = "\u00b5";
        public const string KeyOpenBracket = "\u00b6";
        public const string KeyPeriod = "\u00b7";
        public const string KeyReturn = "\u00b8";
        public const string KeySemicolon = "\u00b9";
        public const string KeyShift = "\u00ba";
        public const string KeySpace = "\u00bb";
        public const string KeyE = "\u00bc";
        public const string KeyO = "\u00bd";
        public const string KeyQ = "\u00be";
        public const string KeyS = "\u00bf";
        public const string KeyT = "\u00c0";
        public const string KeyU = "\u00c1";
        public const string KeyBackSlash = "\u00c2";
        public const string KeyF6 = "\u00c3";
        public const string LesserCrown = "\u00c4";
        public const string Authority = "\u00c5";
        public const string Rank = "\u00c6";
        public const string Watchtower = "\u00c7";
        public const string Heart = "\u00c8";
        public const string SettlementLost = "\u00c9";
        public const string SettlementNew = "\u00ca";
        public const string Tag = "\u00cb";
        public const string Grid = "\u00cc";
        public const string Menu = "\u00cd";
        public const string ClaimLocked = "\u00ce";
        public const string ClaimOutlined = "\u00cf";
        public const string ClaimLockedOutlined = "\u00d0";
        public const string CrownOutlined = "\u00d1";
        public const string Ship = "\u00d2";
        public const string Cache = "\u00d3";
        public const string HexcoinStack = "\u00d4";
        public const string Hexcoin = "\u00d5";
        public const string Mount = "\u00d6";
        public const string Stall = "\u00d7";
        public const string Wheel = "\u00d8";
        public const string Wisp = "\u00d9";
        public const string Withdraw = "\u00da";
        public const string Destination = "\u00db";
        public const string RuinsMini = "\u00dc";
        public const string Transmog = "\u00dd";
        public const string Accessory = "\u00de";
        public const string RuinedClaim = "\u00df";
        public const string Branch = "\u00e0";
        public const string Stability = "\u00e1";
        public const string Track = "\u00e2";
        public const string Emote = "\u00e3";
        public const string Focus = "\u00e4";
        public const string CornerGrab = "\u00e5";
        public const string Globe = "\u00e6";
        public const string MapMarkerMiniCreature = "\u00e7";
        public const string MapMarkerMiniPlayer = "\u00e8";
        public const string Abstract1 = "\u00e9";
        public const string Abstract2 = "\u00ea";
        public const string Abstract3 = "\u00eb";
        public const string Abstract4 = "\u00ec";
        public const string Abstract5 = "\u00ed";
        public const string Abstract6 = "\u00ee";
        public const string Abstract7 = "\u00ef";
        public const string Abstract8 = "\u00f0";
        public const string Abstract9 = "\u00f1";
        public const string Abstract10 = "\u00f2";
        public const string Abstract11 = "\u00f3";
        public const string Abstract12 = "\u00f4";
        public const string Bag = "\u00f5";
        public const string Bell = "\u00f6";
        public const string Cap = "\u00f7";
        public const string Chalice = "\u00f8";
        public const string Droplet = "\u00f9";
        public const string Moon = "\u00fa";
        public const string Music = "\u00fb";
        public const string Sun = "\u00fc";
        public const string TravelerSlayer = "\u00fd";
        public const string TravelerTamer = "\u00fe";
        public const string Water = "\u00ff";
        public const string Windmill = "\u0100";
        public const string Weight = "\u0101";
        public const string ItemSingle = "\u0102";
        public const string ItemStack = "\u0103";
        public const string CargoSingle = "\u0104";
        public const string CargoStack = "\u0105";
        public const string Candy = "\u0106";
        public const string Book = "\u0107";
        public const string Direction = "\u0108";
        public const string Equip = "\u0109";
        public const string Fork = "\u010a";
        public const string Spoon = "\u010b";
        public const string Reel = "\u010c";
        public const string Shift = "\u010d";
        public const string OccupiedRuin = "\u010e";
        public const string Driver = "\u010f";
        public const string Passenger = "\u0110";
        public const string HexiteShard = "\u0111";
        public const string Log = "\u0112";
        public const string Research = "\u0113";
        public const string WindArrow = "\u0114";
        public const string Link = "\u0115";
        public const string ItsGettingAway = "\u0116";
        public const string LetItRun = "\u0117";
        public const string ReelIn = "\u0118";
        public const string SnappingTheLine = "\u0119";
        public const string HeavySwings = "\u011a";
        public const string HewingStrike = "\u011b";
        public const string PullUp = "\u011c";
        public const string Castle = "\u011d";
        public const string Claw = "\u011e";
        public const string DiamondTracking = "\u011f";
        public const string Scroll = "\u0120";

        private static HashSet<char> _allChars;
        private static HashSet<char> AllChars
        {
            get
            {
                if (_allChars == null)
                {
                    _allChars = new HashSet<char>();
                    var enumerable = typeof(BasicIcons)
                        .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                        .Where(fi =>
                        {
                            if (!fi.IsLiteral || fi.IsInitOnly) return false;
                            var value = fi.GetValue(null);
                            if (value == null) return false;
                            var stringValue = (string)value;
                            return !string.IsNullOrWhiteSpace(stringValue);
                        })
                        .Select(f => ((string)f.GetValue(null))[0]);

                    foreach (var c in enumerable)
                    {
                        _allChars.Add(c);
                    }
                }

                return _allChars;
            }
        }

        public static bool IsBasicIcon(this string str) => str.Length == 1 && IsBasicIcon(str[0]);
        public static bool IsBasicIcon(this RishString str) => IsBasicIcon((string)str);
        public static bool IsBasicIcon(this char c) => AllChars.Contains(c);

        public static string FromHotkey(string hotkey)
        {
            if (TryFromHotkey(hotkey, out var unicode))
            {
                return unicode;
            }
            return Placeholder;
        }
        public static bool TryFromHotkey(string hotkey, out string unicode)
        {
            if (TryGetKeyCode(hotkey, out var keyCode))
            {
                return TryFrom(keyCode, out unicode);
            }
            unicode = null;
            return false;
        }

        private static bool TryGetKeyCode(string hotkey, out KeyCode keyCode)
        {
            keyCode = hotkey switch
            {
                "A" => KeyCode.A,
                "B" => KeyCode.B,
                "C" => KeyCode.C,
                "D" => KeyCode.D,
                "E" => KeyCode.E,
                "F" => KeyCode.F,
                "G" => KeyCode.G,
                "H" => KeyCode.H,
                "I" => KeyCode.I,
                "J" => KeyCode.J,
                "K" => KeyCode.K,
                "L" => KeyCode.L,
                "M" => KeyCode.M,
                "N" => KeyCode.N,
                "O" => KeyCode.O,
                "P" => KeyCode.P,
                "Q" => KeyCode.Q,
                "R" => KeyCode.R,
                "S" => KeyCode.S,
                "T" => KeyCode.T,
                "U" => KeyCode.U,
                "V" => KeyCode.V,
                "W" => KeyCode.W,
                "X" => KeyCode.X,
                "Y" => KeyCode.Y,
                "Z" => KeyCode.Z,
                "1" => KeyCode.Alpha1,
                "2" => KeyCode.Alpha2,
                "3" => KeyCode.Alpha3,
                "4" => KeyCode.Alpha4,
                "5" => KeyCode.Alpha5,
                "6" => KeyCode.Alpha6,
                "7" => KeyCode.Alpha7,
                "8" => KeyCode.Alpha8,
                "9" => KeyCode.Alpha9,
                "0" => KeyCode.Alpha0,
                "Tab" => KeyCode.Tab,
                "Caps Lock" => KeyCode.CapsLock,
                "Backspace" => KeyCode.Backspace,
                "Enter" => KeyCode.Return,
                "Shift" => KeyCode.LeftShift,
                "Ctrl" => KeyCode.LeftControl,
                "Alt" => KeyCode.LeftAlt,
                "Space" => KeyCode.Space,
                "Esc" => KeyCode.Escape,
                "F1" => KeyCode.F1,
                "F2" => KeyCode.F2,
                "F3" => KeyCode.F3,
                "F4" => KeyCode.F4,
                "F5" => KeyCode.F5,
                "F6" => KeyCode.F6,
                "F7" => KeyCode.F7,
                "F8" => KeyCode.F8,
                "F9" => KeyCode.F9,
                "F10" => KeyCode.F10,
                "F11" => KeyCode.F11,
                "F12" => KeyCode.F12,
                "`" => KeyCode.BackQuote,
                "-" => KeyCode.Minus,
                "=" => KeyCode.Equals,
                "[" => KeyCode.LeftBracket,
                "]" => KeyCode.RightBracket,
                "\\" => KeyCode.Backslash,
                ";" => KeyCode.Semicolon,
                "'" => KeyCode.Quote,
                "," => KeyCode.Comma,
                "." => KeyCode.Period,
                "/" => KeyCode.Slash,
                "Up" => KeyCode.UpArrow,
                "Left" => KeyCode.LeftArrow,
                "Down" => KeyCode.DownArrow,
                "Right" => KeyCode.RightArrow,
                _ => KeyCode.None
            };

            return keyCode != KeyCode.None;
        }

        public static string From(KeyCode keyCode)
        {
            if (TryFrom(keyCode, out var unicode))
            {
                return unicode;
            }
            return Placeholder;
        }

        public static bool TryFrom(KeyCode keyCode, out string unicode)
        {
            unicode = keyCode switch
            {
                KeyCode.A => unicode = KeyA,
                KeyCode.B => unicode = KeyB,
                KeyCode.C => unicode = KeyC,
                KeyCode.D => unicode = KeyD,
                KeyCode.E => unicode = KeyE,
                KeyCode.F => unicode = KeyF,
                KeyCode.G => unicode = KeyG,
                KeyCode.H => unicode = KeyH,
                KeyCode.I => unicode = KeyI,
                KeyCode.J => unicode = KeyJ,
                KeyCode.K => unicode = KeyK,
                KeyCode.L => unicode = KeyL,
                KeyCode.M => unicode = KeyM,
                KeyCode.N => unicode = KeyN,
                KeyCode.O => unicode = KeyO,
                KeyCode.P => unicode = KeyP,
                KeyCode.Q => unicode = KeyQ,
                KeyCode.R => unicode = KeyR,
                KeyCode.S => unicode = KeyS,
                KeyCode.T => unicode = KeyT,
                KeyCode.U => unicode = KeyU,
                KeyCode.V => unicode = KeyV,
                KeyCode.W => unicode = KeyW,
                KeyCode.X => unicode = KeyX,
                KeyCode.Y => unicode = KeyY,
                KeyCode.Z => unicode = KeyZ,
                KeyCode.Alpha1 or KeyCode.Keypad1 => unicode = Key1,
                KeyCode.Alpha2 or KeyCode.Keypad2 => unicode = Key2,
                KeyCode.Alpha3 or KeyCode.Keypad3 => unicode = Key3,
                KeyCode.Alpha4 or KeyCode.Keypad4 => unicode = Key4,
                KeyCode.Alpha5 or KeyCode.Keypad5 => unicode = Key5,
                KeyCode.Alpha6 or KeyCode.Keypad6 => unicode = Key6,
                KeyCode.Alpha7 or KeyCode.Keypad7 => unicode = Key7,
                KeyCode.Alpha8 or KeyCode.Keypad8 => unicode = Key8,
                KeyCode.Alpha9 or KeyCode.Keypad9 => unicode = Key9,
                KeyCode.Alpha0 or KeyCode.Keypad0 => unicode = Key0,
                KeyCode.Tab => unicode = KeyTab,
                KeyCode.CapsLock => unicode = KeyCapslock,
                KeyCode.Backspace => unicode = KeyBackspace,
                KeyCode.Return => unicode = KeyReturn,
                KeyCode.LeftShift or KeyCode.RightShift => unicode = Shift,
                KeyCode.LeftControl or KeyCode.RightControl => unicode = KeyCtrl,
                KeyCode.LeftAlt or KeyCode.RightAlt => unicode = KeyAlt,
                KeyCode.Space => unicode = KeySpace,
                KeyCode.Escape => unicode = KeyEsc,
                KeyCode.F1 => unicode = KeyF1,
                KeyCode.F2 => unicode = KeyF2,
                KeyCode.F3 => unicode = KeyF3,
                KeyCode.F4 => unicode = KeyF4,
                KeyCode.F5 => unicode = KeyF5,
                KeyCode.F6 => unicode = KeyF6,
                KeyCode.F7 => unicode = KeyF7,
                KeyCode.F8 => unicode = KeyF8,
                KeyCode.F9 => unicode = KeyF9,
                KeyCode.F10 => unicode = KeyF10,
                KeyCode.F11 => unicode = KeyF11,
                KeyCode.F12 => unicode = KeyF12,
                KeyCode.BackQuote => unicode = KeyBacktick,
                KeyCode.Minus or KeyCode.KeypadMinus => unicode = KeyMinus,
                KeyCode.Equals or KeyCode.KeypadEquals => unicode = KeyEquals,
                KeyCode.LeftBracket => unicode = KeyOpenBracket,
                KeyCode.RightBracket => unicode = KeyCloseBracket,
                KeyCode.Backslash => unicode = KeyBackSlash,
                KeyCode.Semicolon => unicode = KeySemicolon,
                KeyCode.Quote => unicode = KeyApostrophe,
                KeyCode.Comma => unicode = KeyComma,
                KeyCode.Period or KeyCode.KeypadPeriod => unicode = KeyPeriod,
                KeyCode.Slash or KeyCode.KeypadDivide => unicode = KeyForwardSlash,
                KeyCode.UpArrow => unicode = ArrowUp,
                KeyCode.LeftArrow => unicode = ArrowLeft,
                KeyCode.DownArrow => unicode = ArrowDown,
                KeyCode.RightArrow => unicode = ArrowRight,
                _ => unicode = null,
            };

            return !string.IsNullOrWhiteSpace(unicode);
        }
    }

    public static class SimplifiedIcons
    {
        public const string None = "";
        public const string Placeholder = "\u0001";
        public const string Stockpile = "\uff5a";
        public const string EmotesLarge = "\uff5b";
        public const string Featured = "\uff5c";
        public const string Rename = "\uff5d";
        public const string Tool = "\uff5e";
        public const string PremiumItem = "\uff5f";
        public const string HexiteShardStore = "\uff60";
        public const string Ability = "\uff61";
        public const string Tier7 = "\uff62";
        public const string Tier8 = "\uff63";
        public const string Tier9 = "\uff64";
        public const string Tier10 = "\uff65";
        public const string Skills = "\uff66";
        public const string Pattern21 = "\uff67";
        public const string Pattern22 = "\uff68";
        public const string Pattern23 = "\uff69";
        public const string Pattern24 = "\uff6a";
        public const string Pattern25 = "\uff6b";
        public const string Pattern26 = "\uff6c";
        public const string Pattern27 = "\uff6d";
        public const string Pattern28 = "\uff6e";
        public const string Pattern29 = "\uff6f";
        public const string Pattern30 = "\uff70";
        public const string Pattern31 = "\uff71";
        public const string Pattern32 = "\uff72";
        public const string Pattern33 = "\uff73";
        public const string Pattern34 = "\uff74";
        public const string Pattern35 = "\uff75";
        public const string Pattern36 = "\uff76";
        public const string Pattern37 = "\uff77";
        public const string Pattern38 = "\uff78";
        public const string Pattern39 = "\uff79";
        public const string Pattern40 = "\uff7a";
        public const string Cape = "\uff7b";
        public const string SwordFlurry = "\uff7c";
        public const string SpearAndShieldShieldbash = "\uff7d";
        public const string ShortswordStrike = "\uff7e";
        public const string ShortswordAutoattack = "\uff7f";
        public const string MaceSmash = "\uff80";
        public const string MaceAutoattack = "\uff81";
        public const string CrossbowAutoattack = "\uff82";
        public const string HuntingBowAutoattack = "\uff83";
        public const string DaggersExposeWeakness = "\uff84";
        public const string DaggersBerserker = "\uff85";
        public const string DaggersAutoattack = "\uff86";
        public const string CrossbowSnipersStance = "\uff87";
        public const string CrossbowLegShot = "\uff88";
        public const string CrossbowHeadshot = "\uff89";
        public const string ClaymoreStrike = "\uff8a";
        public const string ClaymoreAutoattack = "\uff8b";
        public const string Pattern1 = "\uff8c";
        public const string Pattern2 = "\uff8d";
        public const string Pattern3 = "\uff8e";
        public const string Pattern4 = "\uff8f";
        public const string Pattern5 = "\uff90";
        public const string Pattern6 = "\uff91";
        public const string Pattern7 = "\uff92";
        public const string Pattern8 = "\uff93";
        public const string Pattern9 = "\uff94";
        public const string Pattern10 = "\uff95";
        public const string Pattern11 = "\uff96";
        public const string Pattern12 = "\uff97";
        public const string Pattern13 = "\uff98";
        public const string Pattern14 = "\uff99";
        public const string Pattern15 = "\uff9a";
        public const string Pattern16 = "\uff9b";
        public const string Pattern17 = "\uff9c";
        public const string Pattern18 = "\uff9d";
        public const string Pattern19 = "\uff9e";
        public const string Pattern20 = "\uff9f";
        public const string EmblemEditor = "\uffa0";
        public const string Adjust = "\uffa1";
        public const string Audio = "\uffa2";
        public const string Controls = "\uffa3";
        public const string Keybinds = "\uffa4";
        public const string Monitor = "\uffa5";
        public const string Tier1 = "\uffa6";
        public const string Tier2 = "\uffa7";
        public const string Tier3 = "\uffa8";
        public const string Tier4 = "\uffa9";
        public const string Tier5 = "\uffaa";
        public const string Tier6 = "\uffab";
        public const string Lorekeeper = "\uffac";
        public const string Taming = "\uffad";
        public const string Slayer = "\uffae";
        public const string Shakehands = "\uffaf";
        public const string Compass = "\uffb0";
        public const string Capitol = "\uffb1";
        public const string HexiteExchange = "\uffb2";
        public const string Citizen = "\uffb3";
        public const string Noble = "\uffb4";
        public const string Delete = "\uffb5";
        public const string SubmitEmpire = "\uffb6";
        public const string Empire = "\uffb7";
        public const string Bludgeon = "\uffb8";
        public const string Bite = "\uffb9";
        public const string Block = "\uffba";
        public const string Buck = "\uffbb";
        public const string Charge = "\uffbc";
        public const string Cleave = "\uffbd";
        public const string Dodge = "\uffbe";
        public const string Lunge = "\uffbf";
        public const string Parry = "\uffc0";
        public const string Punch = "\uffc1";
        public const string Run = "\uffc2";
        public const string Slash = "\uffc3";
        public const string Stab = "\uffc4";
        public const string Sting = "\uffc5";
        public const string Swing = "\uffc6";
        public const string Hands = "\uffc7";
        public const string Hair = "\uffc8";
        public const string Face = "\uffc9";
        public const string FacePattern = "\uffca";
        public const string Medal = "\uffcb";
        public const string ClaimResearchTools = "\uffcc";
        public const string ClaimResearchSupplies = "\uffcd";
        public const string ClaimResearchMembers = "\uffce";
        public const string ClaimResearchArea = "\uffcf";
        public const string PowerSource = "\uffd0";
        public const string HairColor = "\uffd1";
        public const string FaceColor = "\uffd2";
        public const string Color = "\uffd3";
        public const string Cart = "\uffd4";
        public const string Boat = "\uffd5";
        public const string Belt = "\uffd6";
        public const string ClaimTileAdd = "\uffd7";
        public const string ClaimTileRemove = "\uffd8";
        public const string Vault = "\uffd9";
        public const string Shoes = "\uffda";
        public const string Pants = "\uffdb";
        public const string Map = "\uffdc";
        public const string Head = "\uffdd";
        public const string Gear = "\uffde";
        public const string Flag = "\uffdf";
        public const string Chat = "\uffe0";
        public const string Bug = "\uffe1";
        public const string Shirt = "\uffe2";
        public const string Award = "\uffe3";
        public const string Masonry = "\uffe4";
        public const string Carpentry = "\uffe5";
        public const string Cooking = "\uffe6";
        public const string Farming = "\uffe7";
        public const string Fishing = "\uffe8";
        public const string Foraging = "\uffe9";
        public const string Forestry = "\uffea";
        public const string Hunting = "\uffeb";
        public const string LeatheringWorking = "\uffec";
        public const string Mining = "\uffed";
        public const string Scholar = "\uffee";
        public const string Smithing = "\uffef";
        public const string Tailoring = "\ufff0";
        public const string World = "\ufff1";
        public const string Professions = "\ufff2";
        public const string Buildings = "\ufff3";
        public const string Cargo = "\ufff4";
        public const string Compendium = "\ufff5";
        public const string Construction = "\ufff6";
        public const string Creatures = "\ufff7";
        public const string Exploration = "\ufff8";
        public const string Geography = "\ufff9";
        public const string Inventory = "\ufffa";
        public const string Items = "\ufffb";
        public const string Knowledge = "\ufffc";
        public const string Overview = "\ufffd";
        public const string Resources = "\ufffe";
        public const string Tutorials = "\uffff";
        public const string Journal = "\uff53";
        public const string Domain = "\uff54";
        public const string FacialHair = "\uff55";
        public const string FaceAccessory = "\uff56";
        public const string Prospecting = "\uff57";
        public const string Quests = "\uff58";
        public const string Chest = "\uff59";
        public const string More = "\uff51";
        public const string News = "\uff52";

        private static HashSet<char> _allChars;
        private static HashSet<char> AllChars
        {
            get
            {
                if (_allChars == null)
                {
                    _allChars = new HashSet<char>();
                    var enumerable = typeof(SimplifiedIcons)
                        .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                        .Where(fi =>
                        {
                            if (!fi.IsLiteral || fi.IsInitOnly) return false;
                            var value = fi.GetValue(null);
                            if (value == null) return false;
                            var stringValue = (string)value;
                            return !string.IsNullOrWhiteSpace(stringValue);
                        })
                        .Select(f => ((string)f.GetValue(null))[0]);

                    foreach (var c in enumerable)
                    {
                        _allChars.Add(c);
                    }
                }

                return _allChars;
            }
        }

        public static bool IsSimplifiedIcon(this string str) => str.Length == 1 && IsSimplifiedIcon(str[0]);
        public static bool IsSimplifiedIcon(this RishString str) => IsSimplifiedIcon((string)str);
        public static bool IsSimplifiedIcon(this char c) => AllChars.Contains(c);
    }

    public static class EmpireIcons
    {
        public const string Abstract1 = "\u00e9";
        public const string Abstract2 = "\u00ea";
        public const string Abstract3 = "\u00eb";
        public const string Abstract4 = "\u00ec";
        public const string Abstract5 = "\u00ed";
        public const string Abstract6 = "\u00ee";
        public const string Abstract7 = "\u00ef";
        public const string Abstract8 = "\u00f0";
        public const string Abstract9 = "\u00f1";
        public const string Abstract10 = "\u00f2";
        public const string Abstract11 = "\u00f3";
        public const string Abstract12 = "\u00f4";
        public const string Accessory = "\u00de";
        public const string ArrowDown = "\u0062";
        public const string ArrowLeft = "\u0063";
        public const string ArrowRight = "\u0064";
        public const string ArrowUp = "\u0065";
        public const string Authority = "\u00c5";
        public const string Bag = "\u00f5";
        public const string Bell = "\u00f6";
        public const string Axe = "\u0046";
        public const string Ship = "\u00d2";
        public const string Box = "\u0013";
        public const string WeaponBroken = "\u0066";
        public const string Cache = "\u00d3";
        public const string Cap = "\u00f7";
        public const string Chalice = "\u00f8";
        public const string ChevronDown = "\u0068";
        public const string ChevronLeft = "\u0069";
        public const string ChevronRight = "\u006a";
        public const string ChevronUp = "\u006b";
        public const string Claim = "\u0060";
        public const string ClaimOutlined = "\u00cf";
        public const string Climb = "\u0045";
        public const string EyeClosed = "\u005e";
        public const string Cog = "\u0030";
        public const string RuinsClosed = "\u0054";
        public const string Concussion = "\u0014";
        public const string Cross = "\u006e";
        public const string CrossSwords = "\u006d";
        public const string Crown = "\u0044";
        public const string CrownOutlined = "\u00d1";
        public const string Cube = "\u006f";
        public const string Damage = "\u0070";
        public const string Decrease = "\u0071";
        public const string Diamond = "\u005f";
        public const string Droplet = "\u00f9";
        public const string Durability = "\u0073";
        public const string Emote = "\u00e3";
        public const string Ellipsis = "\u0029";
        public const string Monster = "\u005b";
        public const string Exclaim = "\u0075";
        public const string Eye = "\u0076";
        public const string Fire = "\u0016";
        public const string Focus = "\u00e4";
        public const string Globe = "\u00e6";
        public const string Health = "\u0078";
        public const string Heart = "\u00c8";
        public const string Hexagon = "\u0041";
        public const string Hexagram = "\u005c";
        public const string HexcoinStack = "\u00d4";
        public const string Hexcoin = "\u00d5";
        public const string HostileCreature = "\u004b";
        public const string House = "\u0040";
        public const string Increase = "\u0079";
        public const string Infinite = "\u003f";
        public const string LesserCrown = "\u00c4";
        public const string Light = "\u0019";
        public const string Lock = "\u007b";
        public const string SettlementLost = "\u00c9";
        public const string Gem = "\u005d";
        public const string Stamina = "\u007d";
        public const string Moon = "\u00fa";
        public const string Mount = "\u00d6";
        public const string Music = "\u00fb";
        public const string Move = "\u003d";
        public const string NeutralCreature = "\u005a";
        public const string SettlementNew = "\u00ca";
        public const string RuinsOpen = "\u0053";
        public const string Pentagram = "\u0059";
        public const string Pickaxe = "\u003b";
        public const string Pin = "\u0048";
        public const string Plant = "\u0058";
        public const string Player = "\u0055";
        public const string Plus = "\u0081";
        public const string Question = "\u0082";
        public const string Range = "\u0083";
        public const string Rank = "\u00c6";
        public const string Reset = "\u0039";
        public const string Reticle = "\u0084";
        public const string Wrench = "\u0035";
        public const string RuinedClaim = "\u00df";
        public const string MediumStomach = "\u008b";
        public const string Scythe = "\u0036";
        public const string Shovel = "\u0034";
        public const string Sickness = "\u0011";
        public const string Ice = "\u0018";
        public const string Minus = "\u007c";
        public const string Stack = "\u0087";
        public const string Stall = "\u00d7";
        public const string Star = "\u0089";
        public const string Tetragram = "\u0052";
        public const string Steer = "\u002c";
        public const string Stop = "\u0047";
        public const string Sun = "\u00fc";
        public const string Supplies = "\u0032";
        public const string Swap = "\u008e";
        public const string Tag = "\u00cb";
        public const string Talk = "\u0031";
        public const string Teleport = "\u0074";
        public const string Tool = "\u0086";
        public const string Triangle = "\u0051";
        public const string User = "\u006c";
        public const string Watchtower = "\u00c7";
        public const string Water = "\u00ff";
        public const string Wave = "\u002b";
        public const string Weapon = "\u007e";
        public const string Wheel = "\u00d8";
        public const string Windmill = "\u0100";
        public const string Wisp = "\u00d9";
        public const string Pattern1 = "\uff8c";
        public const string Pattern2 = "\uff8d";
        public const string Pattern3 = "\uff8e";
        public const string Pattern4 = "\uff8f";
        public const string Pattern5 = "\uff90";
        public const string Pattern6 = "\uff91";
        public const string Pattern7 = "\uff92";
        public const string Pattern8 = "\uff93";
        public const string Pattern9 = "\uff94";
        public const string Pattern10 = "\uff95";
        public const string Pattern11 = "\uff96";
        public const string Pattern12 = "\uff97";
        public const string Pattern13 = "\uff98";
        public const string Pattern14 = "\uff99";
        public const string Pattern15 = "\uff9a";
        public const string Pattern16 = "\uff9b";
        public const string Pattern17 = "\uff9c";
        public const string Pattern18 = "\uff9d";
        public const string Pattern19 = "\uff9e";
        public const string Pattern20 = "\uff9f";

        private static HashSet<char> _allChars;
        private static HashSet<char> AllChars
        {
            get
            {
                if (_allChars == null)
                {
                    _allChars = new HashSet<char>();
                    var enumerable = typeof(EmpireIcons)
                        .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                        .Where(fi =>
                        {
                            if (!fi.IsLiteral || fi.IsInitOnly) return false;
                            var value = fi.GetValue(null);
                            if (value == null) return false;
                            var stringValue = (string)value;
                            return !string.IsNullOrWhiteSpace(stringValue);
                        })
                        .Select(f => ((string)f.GetValue(null))[0]);

                    foreach (var c in enumerable)
                    {
                        _allChars.Add(c);
                    }
                }

                return _allChars;
            }
        }

        public static bool IsEmpireIcon(this string str) => IsEmpireIcon(str.Length == 1 ? str[0] : StaticDataHelper.UnicodeStringToChar(str));
        public static bool IsEmpireIcon(this RishString str) => IsEmpireIcon((string)str);
        public static bool IsEmpireIcon(this char c) => AllChars.Contains(c);

        public static bool IsOnlyEmpireIcon(this string str) => IsOnlyEmpireIcon(str.Length == 1 ? str[0] : StaticDataHelper.UnicodeStringToChar(str));
        public static bool IsOnlyEmpireIcon(this RishString str) => IsOnlyEmpireIcon((string)str);
        public static bool IsOnlyEmpireIcon(this char c) => AllChars.Contains(c) && !c.IsBasicIcon() && !c.IsSimplifiedIcon();
    }

    public static class WideIcons
    {
        private static List<string> List { get; } = new() { BasicIcons.Shift };

        private static HashSet<char> _set;
        private static HashSet<char> Set
        {
            get
            {
                if (_set == null)
                {
                    _set = new HashSet<char>();
                    foreach (var symbol in List)
                    {
                        if (symbol.Length != 1) continue;
                        _set.Add(symbol[0]);
                    }
                }

                return _set;
            }
        }

        public static bool IsWideIcon(this string str) => str.Length == 1 && IsWideIcon(str[0]);
        public static bool IsWideIcon(this RishString str) => IsWideIcon((string)str);
        public static bool IsWideIcon(this char c) => Set.Contains(c);
    }
}