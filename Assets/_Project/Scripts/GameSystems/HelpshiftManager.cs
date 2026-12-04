using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;

namespace BitCraft
{
    public class HelpshiftManager
    {
        public static void OpenSupportPage(bool showConfirmation)
        {
            if (showConfirmation)
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Open support webpage?",
                        message =
                            "This will open BitCraft support page in your browser. Do you wish to continue?",
                        submitText = "Yes",
                        showCancel = true,
                        submitAction = OpenInternal,
                    });
                }
            }
            else
            {
                OpenInternal();
            }
        }

        private static async void OpenInternal()
        {
            string authToken = UserPrefs.AuthToken;
            var r = await ApiServerManager.GetSupportUrl(authToken);
            if (r.HasError)
            {
                Log.Error(r.ErrorMessage);
            }
            Multiplatform.API.OpenUrlInBrowser(r.HasError ? "https://clockworklabs.helpshift.com/hc/en/" : r.Result);
        }
    }
}