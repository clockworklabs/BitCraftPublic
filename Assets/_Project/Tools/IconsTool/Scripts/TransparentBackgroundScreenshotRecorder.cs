#if UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;
using Sirenix.OdinInspector;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using BitCraft.IconsTool;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using Unity.Assertions;
using UnityEngine.Rendering;

public class TransparentBackgroundScreenshotRecorder : MonoBehaviour
{
#region public fields
	[Tooltip("A folder will be created with this base name in your project root")]
	public static string folderBaseName = "Screenshots";

#endregion
#region private fields
	private static string folderName = "";
	private static int videoFrame = 0;

	[SerializeField]
	private TextureFormat whiteTextureFormat = TextureFormat.ARGB32;
	[SerializeField]
	private TextureFormat transparentTextureFormat = TextureFormat.ARGB32;

#endregion

	// [Shift S] is the shortcut
	// https://docs.unity3d.com/ScriptReference/MenuItem.html
	[Button]
	[MenuItem("Assets/Take Screenshot Transparent #S")]
	private static void TakeScreenshot()
	{
		var recorder = FindObjectOfType<TransparentBackgroundScreenshotRecorder>();
        if (recorder == null)
        {
            return;
        }
        
		Camera mainCam = recorder.GetComponent<Camera>();

		string finalScreenshotPath = "";
		bool saveDebugScreenshots = true;
		videoFrame = 0;

		EditorCoroutineUtility.StartCoroutineOwnerless(TransparentBackgroundScreenshotRecorder.CaptureFrameScreenshot(mainCam, finalScreenshotPath, saveDebugScreenshots));
	}

	public static IEnumerator CaptureFrameScreenshot(Camera mainCam, string finalScreenshotPath, bool saveDebugScreenshots, Vector2Int? finalSize = null)
	{
		// Let newly activated icon components update before capturing both passes.
		yield return null;
		var timer = System.Diagnostics.Stopwatch.StartNew();
		videoFrame += 1;
		var outputSize = finalSize ?? new Vector2Int(mainCam.pixelWidth, mainCam.pixelHeight);
		if (outputSize.x <= 0 || outputSize.y <= 0)
		{
			throw new System.ArgumentOutOfRangeException(nameof(finalSize), "Icon dimensions must be positive.");
		}

		var previousBackground = mainCam.backgroundColor;
		var previousClearFlags = mainCam.clearFlags;
		var previousTarget = mainCam.targetTexture;
		var previousActive = RenderTexture.active;
		var previousAspect = mainCam.aspect;
		RenderTexture captureTarget = null;
		RenderTexture scaledTarget = null;
		Texture2D textureBlack = null;
		Texture2D textureWhite = null;
		Texture2D textureTransparentBackground = null;
		try
		{
			// Keep the existing Game View resolution for supersampling, but read
			// back only the final icon size. Unity pools these temporary targets.
			captureTarget = RenderTexture.GetTemporary(mainCam.pixelWidth, mainCam.pixelHeight, 24, RenderTextureFormat.ARGB32);
			scaledTarget = RenderTexture.GetTemporary(outputSize.x, outputSize.y, 0, RenderTextureFormat.ARGB32);
			textureBlack = new Texture2D(outputSize.x, outputSize.y, TextureFormat.ARGB32, false);
			textureWhite = new Texture2D(outputSize.x, outputSize.y, TextureFormat.ARGB32, false);
			textureTransparentBackground = new Texture2D(outputSize.x, outputSize.y, TextureFormat.ARGB32, false);
			mainCam.clearFlags = CameraClearFlags.SolidColor;

			CaptureBackground(mainCam, Color.black, captureTarget, scaledTarget, textureBlack);
			CaptureBackground(mainCam, Color.white, captureTarget, scaledTarget, textureWhite);
			CalculateOutputTexture(textureTransparentBackground, textureBlack, textureWhite);
			var captureMilliseconds = timer.ElapsedMilliseconds;

			if (saveDebugScreenshots)
			{
				CreateNewFolderForScreenshots();
				SavePng(textureTransparentBackground, "shot");
				SavePng(textureBlack, "textureBlack");
				SavePng(textureWhite, "textureWhite");
			}
			if (!string.IsNullOrWhiteSpace(finalScreenshotPath))
			{
				SavePngToExactPath(textureTransparentBackground, finalScreenshotPath);
			}
			Debug.Log($"Icon capture: {captureMilliseconds} ms rendering/transparency, {timer.ElapsedMilliseconds - captureMilliseconds} ms saving/importing ({finalScreenshotPath})");
		}
		finally
		{
			mainCam.backgroundColor = previousBackground;
			mainCam.clearFlags = previousClearFlags;
			mainCam.targetTexture = previousTarget;
			mainCam.aspect = previousAspect;
			RenderTexture.active = previousActive;
			if (captureTarget != null) RenderTexture.ReleaseTemporary(captureTarget);
			if (scaledTarget != null) RenderTexture.ReleaseTemporary(scaledTarget);
			if (textureBlack != null) DestroyImmediate(textureBlack);
			if (textureWhite != null) DestroyImmediate(textureWhite);
			if (textureTransparentBackground != null) DestroyImmediate(textureTransparentBackground);
		}
	}

	private static void CaptureBackground(Camera camera, Color background, RenderTexture captureTarget,
		RenderTexture scaledTarget, Texture2D output)
	{
		camera.backgroundColor = background;
		if (GraphicsSettings.currentRenderPipeline != null)
		{
			// StandardRequest includes the camera stack, matching the Game View.
			RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = captureTarget });
		}
		else
		{
			camera.targetTexture = captureTarget;
			camera.Render();
		}
		Graphics.Blit(captureTarget, scaledTarget);
		RenderTexture.active = scaledTarget;
		output.ReadPixels(new Rect(0, 0, output.width, output.height), 0, 0, false);
	}

	private static void CreateNewFolderForScreenshots()
	{
		// Find a folder name that doesn't exist yet. Append number if necessary.
		folderName = folderBaseName;
		int count = 1;
		while (System.IO.Directory.Exists(folderName))
		{
			folderName = folderBaseName + count;
			count++;
		}
		System.IO.Directory.CreateDirectory(folderName); // Create the folder
	}

	private static void CalculateOutputTexture(Texture2D textureTransparentBackground, Texture2D textureBlack, Texture2D textureWhite)
	{
		// Bulk pixel access avoids a native call for every channel of every pixel.
		var black = textureBlack.GetPixels();
		var white = textureWhite.GetPixels();
		for (var i = 0; i < black.Length; i++)
		{
			var alpha = 1.0f - (white[i].r - black[i].r);
			var color = alpha <= 0 ? Color.clear : black[i] / alpha;
			color.a = alpha;
			black[i] = color;
		}
		textureTransparentBackground.SetPixels(black);
	}

	private static void SavePng(Texture2D textureTransparentBackground, string filename)
	{
		string name = string.Format("{0}/{1:D04} {2}.png", folderName, videoFrame, filename);
		var pngShot = textureTransparentBackground.EncodeToPNG();
		File.WriteAllBytes(name, pngShot);
	}

	private static void SavePngToExactPath(Texture2D textureTransparentBackground, string path)
	{
		var pngShot = textureTransparentBackground.EncodeToPNG();
		File.WriteAllBytes(path, pngShot);

		var normalizedPath = path.Replace('\\', '/');
		string projPath = normalizedPath.Substring(normalizedPath.IndexOf("Assets/", System.StringComparison.Ordinal));
		// Import only this PNG instead of scanning the entire project.
		AssetDatabase.ImportAsset(projPath);
		Debug.Log($"SavePngToExactPath() : proj_path : {projPath}");

		// Re-import the png file as "Sprite" instead of "Default Texture".
		var ti = AssetImporter.GetAtPath(projPath) as TextureImporter;
		if (ti.spritePixelsPerUnit != 100 || ti.mipmapEnabled || ti.textureType != TextureImporterType.Sprite)
		{
			ti.spritePixelsPerUnit = 100;
			ti.mipmapEnabled = false;
			ti.textureType = TextureImporterType.Sprite;
			ti.SaveAndReimport();
		}

		// Mark the asset as Addressable and add it to Remote Assets group.
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        AddressableAssetGroup g = settings.FindGroup("Remote Assets");
		Assert.IsNotNull(g);

        // Expected Outputs:
        // projPath: Assets/_Project/StaticAssets/_AddressedAssets/Sprites/Collectible/Hairstyle/Bald.png
        // address: Sprites/GeneratedIcons/Other/Cosmetics/MaskPattern/TestNameHere
        var address = projPath;
        if (address.Contains("/GeneratedIcons/"))
        {
            //Special case for layer called "GeneratedIcons"
            address = "Sprites/" + address[address.IndexOf("GeneratedIcons")..];
        }
		address = address.Replace("Assets/_Project/StaticAssets/_AddressedAssets/Sprites/", "Sprites/GeneratedIcons/Other/")
							.Replace("Other/Items/", "Items/")
							.Replace("Other/Cargo/", "Cargo/")
							.Replace(".png", "");

		string guid = AssetDatabase.AssetPathToGUID(projPath);
		var entry = settings.CreateOrMoveEntry(guid, g);
		entry.address = address;
		settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
		AssetDatabase.SaveAssets();
	}

	public static Texture2D Resize(Texture2D texture2D, int targetX, int targetY)
	{
		RenderTexture rt = new RenderTexture(targetX, targetY, 24, RenderTextureFormat.ARGB32, 0);
		RenderTexture.active = rt;
		Graphics.Blit(texture2D, rt);
		Texture2D result = new Texture2D(targetX, targetY, TextureFormat.ARGB32, false);
		result.ReadPixels(new Rect(0, 0, targetX, targetY), 0, 0);
		result.Apply();
		return result;
	}

	// https://stackoverflow.com/questions/44264468/convert-rendertexture-to-texture2d
	private Texture2D toTexture2D(RenderTexture rTex)
	{
		// ReadPixels looks at the active RenderTexture.
		RenderTexture.active = rTex;

		Texture2D tex = new Texture2D(rTex.width, rTex.height, this.transparentTextureFormat, false);
		tex.ReadPixels(new Rect(0, 0, rTex.width, rTex.height), 0, 0);
		tex.Apply();
		return tex;
	}
}
#endif
