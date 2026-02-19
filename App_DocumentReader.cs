using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class App_DocumentReader : MonoBehaviour
{
	private OS_Window window;

	public TMP_Text text;

	public TMP_Text pageCounter;

	public Button rightButton;

	public Button leftButton;

	private RectTransform rectTransform;

	private string[] pages;

	private int curPage;

	private void Start()
	{
		window = GetComponent<OS_Window>();
		string text = "";
		text = ((!(window.file.fileInfo.textAssetData == null)) ? window.file.fileInfo.textAssetData.text : window.file.fileInfo.data);
		text = DarkMachineFunctions.ProcessText(text);
		pages = new string[1] { text };
		if (text.Contains("</page>"))
		{
			pages = text.Split("</page>");
		}
		for (int i = 0; i < pages.Length; i++)
		{
			if (pages[i].Length > 0)
			{
				pages[i] = pages[i].TrimStart();
			}
		}
		this.text.text = pages[0];
		rectTransform = GetComponent<RectTransform>();
		UpdateButtons();
	}

	public void ChangePage(int i)
	{
		if (curPage + i >= 0 && curPage + i < pages.Length)
		{
			curPage += i;
			text.text = pages[curPage];
			OS_Manager.soundPlayer.PlaySound("os:click");
			UpdateButtons();
		}
	}

	private void UpdateButtons()
	{
		if (pages.Length > 1)
		{
			pageCounter.text = $"Page {curPage + 1}/{pages.Length}";
		}
		else
		{
			pageCounter.text = "";
		}
		if (curPage + 1 >= pages.Length)
		{
			rightButton.gameObject.SetActive(value: false);
		}
		else
		{
			rightButton.gameObject.SetActive(value: true);
		}
		if (curPage - 1 < 0)
		{
			leftButton.gameObject.SetActive(value: false);
		}
		else
		{
			leftButton.gameObject.SetActive(value: true);
		}
	}
}
