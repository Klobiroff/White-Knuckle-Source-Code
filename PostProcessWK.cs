using System;
using UnityEngine.Rendering.PostProcessing;

[Serializable]
[PostProcess(typeof(PostProcessWKRenderer), PostProcessEvent.AfterStack, "Dark Machine/Post Process WK", true)]
public sealed class PostProcessWK : PostProcessEffectSettings
{
	public FloatParameter amount = new FloatParameter
	{
		value = 1f
	};
}
