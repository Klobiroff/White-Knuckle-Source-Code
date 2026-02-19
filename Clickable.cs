using System.Collections.Generic;
using UnityEngine;

public interface Clickable
{
	void Interact(ENT_Player p, string s)
	{
	}

	void Interact(ENT_Player p, List<string> s)
	{
		Interact(p, s[0]);
	}

	void Interact(ENT_Player p, ENT_Player.Hand hand)
	{
	}

	void StartInteract(ENT_Player p, string s)
	{
	}

	void StopInteract(ENT_Player p, string s)
	{
	}

	void StopInteract(ENT_Player p, ENT_Player.Hand hand, string s)
	{
	}

	bool CanInteract(ENT_Player p, ENT_Player.Hand hand)
	{
		return true;
	}

	ObjectTagger GetTagger()
	{
		return null;
	}

	GameObject GetGameObject()
	{
		return null;
	}
}
