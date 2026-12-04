using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    //This needs to be outside `Editor` folders to allow runtime types to access it
    public static class EditorPrefsKeys
    {
        public const string QUICKSTART_SKIP_LANDDING_PAGE = "QUICKSTART_SKIP_SPLASH_SCREEN";
        public const string QUICKSTART_AUTO_LOGIN = "QUICKSTART_AUTO_LOGIN";
        public const string QUICKSTART_SKIP_ONBOARDING = "QUICKSTART_SKIP_TUTORIAL";
        public const string FORCE_INTRO_CINEMATIC = "FORCE_INTRO_CINEMATIC";
        public const string QUICKSTART_GM_OVERRIDE = "QUICKSTART_GM_OVERRIDE";
    }
}
