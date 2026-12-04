using UnityEngine;
using System.Collections;
using UnityEngine.UI.ProceduralImage;

[ModifierID("Round")]
public class RoundModifier : ProceduralImageModifier {
	#region implemented abstract members of ProceduralImageModifier
	[SerializeField]
	private float radius = 0.5f;

	public override Vector4 CalculateRadius (Rect imageRect){
		float r = Mathf.Min (imageRect.width,imageRect.height)*radius;
		return new Vector4 (r,r,r,r);
	}
	#endregion
}
