using BitCraft.UI.Randy;

namespace BitCraft.Audio
{
    public class LoginScreenAudio
    {
        private LoginScreenAudioMap map;

        public LoginScreenAudio(LoginScreenAudioMap map)
        {
            this.map = map;
            TitleScreen.LandingScreen.Dismissed += LandingPageDismissed;
        }

        private void LandingPageDismissed()
        {
            Audio.PlayOneShot(map.PressAnyButtonToStart);
        }
    }
}