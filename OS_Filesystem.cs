using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class OS_Filesystem : MonoBehaviour
{
	[Serializable]
	public class FileInfo
	{
		public enum fileType
		{
			program,
			folder,
			data,
			alias,
			image,
			audio,
			text
		}

		public string name;

		[HideInInspector]
		public string location = "Desktop/";

		public fileType type;

		public string data;

		public TextAsset textAssetData;

		public Sprite imageAssetData;

		public bool useCustomFiletype = true;

		public bool openOnInitialize;

		internal bool hasInitialized;

		public List<FileInfo> children;

		[DoNotSerialize]
		public FileInfo parent;

		public Sprite icon;

		public Sprite openIcon;

		[HideInInspector]
		public OS_File fileObject;

		public Vector2 position;

		[HideInInspector]
		public OS_Window targetWindow;

		public OS_Window windowAsset;

		public bool useWorldPosition;

		[HideInInspector]
		public bool open;

		internal void DeleteChild(FileInfo file)
		{
			Debug.Log("Deleting Child: " + file.name);
			if (file.open)
			{
				file.fileObject.CloseFileRecursive();
			}
			children.Remove(file);
			UnityEngine.Object.Destroy(file.fileObject.gameObject);
		}
	}

	[Serializable]
	public class FileInfoDefault
	{
		public string name;

		public FileInfo info;
	}

	[Serializable]
	public class IconType
	{
		public string name;

		public Sprite icon;

		public Sprite openIcon;
	}

	private OS_Manager os;

	public OS_Folder desktop;

	public List<FileInfo> desktopFiles;

	public List<FileInfo> fileSystem;

	public OS_File filePrefab;

	public List<IconType> icons = new List<IconType>();

	public Sprite folderDefaultIcon;

	public Sprite folderOpenDefaultIcon;

	public OS_Folder folderApp;

	public List<FileInfoDefault> defaultFiletypes = new List<FileInfoDefault>();

	private void OnEnable()
	{
	}

	private void OnDisable()
	{
	}

	public void Initialize(OS_Manager o)
	{
		os = o;
		fileSystem = new List<FileInfo>();
		FileInfo fileInfo = new FileInfo();
		fileInfo.name = "Desktop";
		fileInfo.location = "";
		fileInfo.type = FileInfo.fileType.folder;
		fileInfo.open = true;
		fileInfo.targetWindow = desktop;
		List<FileInfo> fileList = (fileInfo.children = UnityEngine.Object.Instantiate(o.worldInterface.desktopData).GetFiles());
		desktop.file = UnityEngine.Object.Instantiate(filePrefab, desktop.transform.position, Quaternion.identity, desktop.transform.parent);
		desktop.file.Initialize(fileInfo, desktop, os);
		desktop.file.gameObject.SetActive(value: false);
		fileSystem.Add(fileInfo);
		CreateFiles(fileList, desktop);
	}

	private void Update()
	{
	}

	public void CreateFiles(List<FileInfo> fileList, OS_Folder folder)
	{
		if (fileList == null)
		{
			fileList = new List<FileInfo>();
		}
		foreach (FileInfo file in fileList)
		{
			UnityEngine.Object.Instantiate(filePrefab, file.position, Quaternion.identity, folder.contents.transform).Initialize(file, folder, os);
			folder.AddFile(file);
		}
	}

	public OS_File CreateFiles(FileInfo file, OS_Folder folder)
	{
		OS_File oS_File = UnityEngine.Object.Instantiate(filePrefab, file.position, Quaternion.identity, folder.contents.transform);
		oS_File.Initialize(file, folder, os);
		return oS_File;
	}

	public OS_File CreateFile(FileInfo file, OS_Folder folder)
	{
		if (file.type == FileInfo.fileType.folder)
		{
			if (file.icon == null)
			{
				file.icon = GetIcon("folder").icon;
				file.openIcon = GetIcon("folder").openIcon;
			}
			file.windowAsset = folderApp;
		}
		OS_File oS_File = UnityEngine.Object.Instantiate(filePrefab, file.position, Quaternion.identity);
		oS_File.transform.SetParent(folder.contents.transform, worldPositionStays: true);
		oS_File.Initialize(file, folder, os);
		folder.AddFile(file);
		return oS_File;
	}

	public void CreateFolder(string name, OS_Folder location, Sprite icon = null)
	{
	}

	public IconType GetIcon(string name)
	{
		foreach (IconType icon in icons)
		{
			if (icon.name == name)
			{
				return icon;
			}
		}
		return icons[0];
	}

	public FileInfo GetDefaultFiletype(string name)
	{
		foreach (FileInfoDefault defaultFiletype in defaultFiletypes)
		{
			if (defaultFiletype.name == name)
			{
				return defaultFiletype.info;
			}
		}
		return defaultFiletypes[0].info;
	}
}
