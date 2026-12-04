using System.IO;
using UnityEditor;
using UnityEngine;

[ExecuteInEditMode]
public class GradientFogBaker : MonoBehaviour
{
    public Gradient gradient;
    Texture2D gradTex;

    void OnValidate()
    {
        gradTex = GradientToTexture(gradient);
    }

    void Start()
    {
        gradTex = GradientToTexture(gradient);
    }

    public void BakeGradient()
    {
        string date = System.DateTime.Now.ToString();
        date = date.Replace("/", "-");
        date = date.Replace(" ", "_");
        date = date.Replace(":", "-");
        string texturePath = "/_Project/StaticAssets/Textures/FogGradients/Gradient" + date + ".png";

        File.WriteAllBytes(Application.dataPath + texturePath, gradTex.EncodeToPNG());
        AssetDatabase.Refresh();
    }

    Texture2D GradientToTexture(Gradient g)
    {
        Texture2D tex = new Texture2D(128, 1);
        for (int i = 0; i < 128; i++)
        {
            tex.SetPixel(i, 0, gradient.Evaluate(((float)i) / 128.0f));
        }
        tex.wrapMode = TextureWrapMode.Clamp;

        tex.Apply();
        return tex;
    }
}