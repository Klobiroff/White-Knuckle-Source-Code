using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_ScoreScreen : MonoBehaviour
{
	public bool useTipText = true;

	public TMP_Text tipText;

	public bool useDeathText = true;

	public TMP_Text deathText;

	public bool isChallengeScreen;

	public TMP_Text scoreRankText;

	public Image scoreRankImage;

	public TMP_Text timeDifferenceText;

	public void ShowScreen()
	{
		if (isChallengeScreen)
		{
			PlayMedalAnimation();
		}
	}

	public void SetTip(string tip)
	{
		if (useTipText && tipText != null)
		{
			tipText.text = tip;
		}
	}

	public void SetDeathText(string text)
	{
		if (useDeathText && deathText != null)
		{
			deathText.text = text;
		}
	}

	public void SetMedalInfo(string medalTitle, Sprite medalImage, Color textColor)
	{
		scoreRankImage.sprite = medalImage;
		scoreRankText.text = medalTitle;
		scoreRankText.color = textColor;
	}

	public void PlayMedalAnimation()
	{
		StartCoroutine(MedalAnimator());
		IEnumerator MedalAnimator()
		{
			Color textColor = scoreRankText.color;
			scoreRankImage.transform.localScale = Vector3.one * 1.8f;
			scoreRankImage.color = Color.clear;
			scoreRankText.color = Color.clear;
			yield return new WaitForSecondsRealtime(0.5f);
			scoreRankImage.DOColor(Color.white, 0.5f).SetUpdate(isIndependentUpdate: true);
			yield return scoreRankImage.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 5, 0.5f).SetUpdate(isIndependentUpdate: true).WaitForCompletion();
			yield return scoreRankImage.transform.DOScale(1f, 0.35f).SetUpdate(isIndependentUpdate: true).SetEase(Ease.InCirc)
				.WaitForCompletion();
			scoreRankImage.transform.DOPunchRotation(Vector3.one * 3f, 0.5f).SetUpdate(isIndependentUpdate: true);
			yield return scoreRankImage.transform.DOPunchScale(Vector3.one * 0.2f, 0.5f, 5, 0.5f).SetUpdate(isIndependentUpdate: true).WaitForCompletion();
			scoreRankText.DOColor(textColor, 0.5f).SetUpdate(isIndependentUpdate: true);
		}
	}

	public void PlayTimeReductionAnimation(float timeReduction)
	{
		if (!(timeDifferenceText == null))
		{
			StartCoroutine(TimeAnimator());
		}
		IEnumerator TimeAnimator()
		{
			Color textColor = Color.green;
			timeDifferenceText.gameObject.SetActive(value: true);
			timeDifferenceText.transform.localScale = Vector3.one * 1.8f;
			timeDifferenceText.text = "-" + DarkMachineFunctions.SecondsToTimeString(timeReduction, "mm\\:ss\\:ff");
			yield return new WaitForSecondsRealtime(0.5f);
			timeDifferenceText.DOColor(Color.white, 0.5f).SetUpdate(isIndependentUpdate: true);
			yield return timeDifferenceText.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 5, 0.5f).SetUpdate(isIndependentUpdate: true).WaitForCompletion();
			yield return timeDifferenceText.transform.DOScale(1f, 0.35f).SetUpdate(isIndependentUpdate: true).SetEase(Ease.InCirc)
				.WaitForCompletion();
			timeDifferenceText.transform.DOPunchRotation(Vector3.one * 3f, 0.5f).SetUpdate(isIndependentUpdate: true);
			yield return timeDifferenceText.transform.DOPunchScale(Vector3.one * 0.2f, 0.5f, 5, 0.5f).SetUpdate(isIndependentUpdate: true).WaitForCompletion();
			yield return timeDifferenceText.DOColor(textColor, 0.5f).SetUpdate(isIndependentUpdate: true);
		}
	}
}
