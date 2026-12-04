using BitCraft.DeveloperTools;
using UnityEngine;

public class FPSDisplay : IDeveloperTool
{
    // NOTE: This delta time will include the time it takes to render the editor as well,
    // so it will always be lower than the targetFrameRate and the editor's stats FPS
    // when run in the editor
    private float _deltaTimeFromLastSample;
    private int _frameCount;
    private readonly float _sampleFrequency = 4.0f; // 4 hz
    private float _frameDuration;
    private GUIStyle style = new GUIStyle();

    public bool IsEnabled { get; set; }
    public KeyCode Hotkey => KeyCode.F6;
    public string Name => "FPS Display";

    void IDeveloperTool.OnToggle()
    {
        IsEnabled = !IsEnabled;
    }

    public void DoUpdate()
    {
        _frameCount += 1;
        _deltaTimeFromLastSample += Time.unscaledDeltaTime;
        if (_deltaTimeFromLastSample > 1.0f / _sampleFrequency)
        {
            _frameDuration = _deltaTimeFromLastSample / _frameCount;
            _deltaTimeFromLastSample = 0;
            _frameCount = 0;
        }
    }

    public void DoGUI()
    {
        if (!IsEnabled)
        {
            return;
        }

        int w = Screen.width, h = Screen.height;

        var rect = new Rect(0, 0, w, h * 2 / 100);
        style.alignment = TextAnchor.UpperLeft;
        style.fontSize = h * 2 / 100;
        style.normal.textColor = new Color(0.0f, 0.0f, 0.5f, 1.0f);

        var msec = _frameDuration * 1000.0f;
        var fps = 1.0f / _frameDuration;
        var text = string.Format("{0:0.0} ms ({1:0.} fps)", msec, fps);

        GUI.Label(rect, text, style);
    }
}
