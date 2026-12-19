using System.IO;
using CUCoreLib.Helpers;
using HarmonyLib;
using TonnyOverhaul.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TonnyOverhaul.Features.Character;

[HarmonyPatch(typeof(PreRunScript))]
internal static class CharSelectPatches {
	private const string CardName = "ToChar";

	private static Sprite TransparentSprite {
		get {
			if (field != null) return field;

			var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			tex.SetPixel(0, 0, Color.clear);
			tex.Apply();
			field = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 100f);
			return field;
		}
	}

	[HarmonyPatch("Start"), HarmonyPostfix]
	private static void StartPost(PreRunScript __instance) {
		if (__instance == null) return;

		CreateSlot(__instance);

		if (!ToIdentity.HasMp) {
			for (var i = 0; i < 3 && i < __instance.charImages.Count; i++) {
				LockUi(__instance.charImages[i]);

				if (__instance.charInnerImages is not null && i < __instance.charInnerImages.Count)
					LockUi(__instance.charInnerImages[i]);

				if (__instance.charPodiums is not null && i < __instance.charPodiums.Count)
					LockUi(__instance.charPodiums[i]);
			}

			PreRunScript.characterSelected = ToIdentity.CharType;
		}

		AccessTools.Method(typeof(PreRunScript), "UpdateCharacterText")?.Invoke(__instance, null);
	}

	[HarmonyPatch(nameof(PreRunScript.SelectCharacter)), HarmonyPrefix]
	private static bool SelectCharacterPref(int chr) {
		if (!ToIdentity.HasMp && chr is >= 0 and < 3) return false;

		return true;
	}

	[HarmonyPatch("HandleCharacterSelect"), HarmonyPrefix]
	private static bool HandleCharacterSelectPref(PreRunScript __instance) {
		if (__instance.charImages is null) return true;

		var dt = Time.unscaledDeltaTime * 5f;

		for (var i = 0; i < __instance.charImages.Count; i++) {
			var locked = i != ToIdentity.CharType && (!ToIdentity.HasMp || (i != 0 && PlayerPrefs.GetInt("wonchar" + (i - 1)) <= 0));

			if (locked) {
				__instance.charImages[i].color = Color.Lerp(__instance.charImages[i].color, new Color(0.25f, 0.25f, 0.25f), dt);

				if (__instance.charInnerImages is not null && i < __instance.charInnerImages.Count)
					__instance.charInnerImages[i].color = Color.black;

				if (__instance.charPodiums is not null && i < __instance.charPodiums.Count)
					__instance.charPodiums[i].color = Color.Lerp(__instance.charPodiums[i].color, new Color(1f, 1f, 1f, 0f), dt);
			} else if (i == PreRunScript.characterSelected) {
				__instance.charImages[i].color = Color.Lerp(__instance.charImages[i].color, Color.white, dt);

				if (__instance.charInnerImages is not null && i < __instance.charInnerImages.Count)
					__instance.charInnerImages[i].color = Color.Lerp(__instance.charInnerImages[i].color, Color.white, dt);

				if (__instance.charPodiums is not null && i < __instance.charPodiums.Count) {
					var a = Mathf.PingPong(Time.unscaledTime * 0.5f, 0.5f);
					__instance.charPodiums[i].color = Color.Lerp(__instance.charPodiums[i].color, new Color(1f, 1f, 1f, a), dt);
				}
			} else {
				__instance.charImages[i].color = Color.Lerp(__instance.charImages[i].color, new Color(0.5f, 0.5f, 0.5f), dt);

				if (__instance.charInnerImages is not null && i < __instance.charInnerImages.Count)
					__instance.charInnerImages[i].color = Color.Lerp(__instance.charInnerImages[i].color, new Color(0.3f, 0.3f, 0.3f), dt);

				if (__instance.charPodiums is not null && i < __instance.charPodiums.Count)
					__instance.charPodiums[i].color = Color.Lerp(__instance.charPodiums[i].color, new Color(1f, 1f, 1f, 0f), dt);
			}
		}

		return false;
	}

	private static void CreateSlot(PreRunScript menu) {
		if (menu == null || menu.charImages is null || menu.charImages.Count < 3 ||
		    menu.charImages.Count > ToIdentity.CharType) return;

		var srcCard = menu.charImages[0];
		var srcInner = menu.charInnerImages is {Count: > 0} ? menu.charInnerImages[0] : null;
		var srcPodium = menu.charPodiums is {Count: > 0} ? menu.charPodiums[0] : null;
		if (srcCard == null) return;

		var cardGo = Object.Instantiate(srcCard.gameObject, srcCard.transform.parent, false);
		cardGo.name = CardName;
		var cardImg = cardGo.GetComponent<Image>();

		var outerPath = Path.Combine(Path.GetDirectoryName(Plugin.Instance.Info.Location), "Assets", "Sprites", "MainMenu", "CharOuter.png");
		cardImg.sprite = File.Exists(outerPath)
			? AssetLoader.LoadSpriteFromFile(outerPath, 100f)
			: TransparentSprite;

		if (cardGo.TryGetComponent<UITooltip>(out var tip)) Object.Destroy(tip);

		if (cardGo.TryGetComponent<Button>(out var btn)) {
			btn.interactable = true;
			btn.onClick = new Button.ButtonClickedEvent();
			btn.onClick.AddListener(() => menu.SelectCharacter(ToIdentity.CharType));
		}

		Image? innerImg = null;
		if (srcInner != null) {
			if (srcInner.transform.IsChildOf(srcCard.transform)) {
				var relPath = GetRelativePath(srcCard.transform, srcInner.transform);
				var innerTr = cardGo.transform.Find(relPath);
				if (innerTr != null) innerImg = innerTr.GetComponent<Image>();
			} else {
				var innerGo = Object.Instantiate(srcInner.gameObject, srcInner.transform.parent, false);
				innerGo.name = CardName + "Inner";
				innerImg = innerGo.GetComponent<Image>();
			}
		}

		Image? podiumImg = null;
		if (srcPodium != null) {
			if (srcPodium.transform.IsChildOf(srcCard.transform)) {
				var relPath = GetRelativePath(srcCard.transform, srcPodium.transform);
				var podiumTr = cardGo.transform.Find(relPath);
				if (podiumTr != null) podiumImg = podiumTr.GetComponent<Image>();
			} else {
				var podiumGo = Object.Instantiate(srcPodium.gameObject, srcPodium.transform.parent, false);
				podiumGo.name = CardName + "Podium";
				podiumImg = podiumGo.GetComponent<Image>();
			}
		}

		cardImg.type = Image.Type.Simple;
		cardImg.preserveAspect = true;
		var sprite = AssetLoader.LoadSpriteFromPluginFolder(Plugin.Instance, Path.Combine("Assets", "Sprites", "MainMenu", "CharInner.png"), 100f);
		if (innerImg != null) {
			if (sprite != null) {
				innerImg.sprite = sprite;
				innerImg.color = Color.white;
			}

			innerImg.type = Image.Type.Simple;
			innerImg.preserveAspect = true;

			var innerRt = innerImg.rectTransform;

			if (innerImg.transform.IsChildOf(cardGo.transform)) {
				innerRt.anchorMin = Vector2.zero;
				innerRt.anchorMax = Vector2.one;
				innerRt.pivot = new Vector2(0.5f, 0.5f);
				innerRt.offsetMin = Vector2.zero;
				innerRt.offsetMax = Vector2.zero;
				innerRt.localScale = Vector3.one;
				innerRt.localRotation = Quaternion.identity;
			} else {
				var outerRt = cardImg.rectTransform;

				innerRt.anchorMin = outerRt.anchorMin;
				innerRt.anchorMax = outerRt.anchorMax;
				innerRt.pivot = outerRt.pivot;
				innerRt.sizeDelta = outerRt.sizeDelta;
				innerRt.localScale = outerRt.localScale;
				innerRt.localRotation = outerRt.localRotation;

				if (innerRt.parent == outerRt.parent) innerRt.anchoredPosition = outerRt.anchoredPosition;
				else innerRt.position = outerRt.position;
			}
		}

		menu.charImages.Add(cardImg);
		if (menu.charInnerImages != null && innerImg != null) menu.charInnerImages.Add(innerImg);
		if (menu.charPodiums != null && podiumImg != null) menu.charPodiums.Add(podiumImg);

		MoveCards(menu);
	}

	private static void MoveCards(PreRunScript menu) {
		if (menu.charImages.Count < 4) return;

		var x0 = menu.charImages[0].rectTransform.anchoredPosition.x;
		var x2 = menu.charImages[2].rectTransform.anchoredPosition.x;
		var center = (x0 + x2) * 0.5f;

		var halfSpan = Mathf.Abs(x2 - x0) * 0.5f * 1.15f;
		if (halfSpan < 1f) return;

		for (var i = 0; i < 4; i++) {
			var t = -1f + 2f * i / 3f;
			var targetX = center + t * halfSpan;
			var rt = menu.charImages[i].rectTransform;
			var deltaX = targetX - rt.anchoredPosition.x;

			rt.anchoredPosition = new Vector2(targetX, rt.anchoredPosition.y);

			var cardTr = menu.charImages[i].transform;

			if (menu.charInnerImages is not null && i < menu.charInnerImages.Count) {
				var inner = menu.charInnerImages[i];
				if (inner != null && !inner.transform.IsChildOf(cardTr)) {
					var pos = inner.rectTransform.anchoredPosition;
					inner.rectTransform.anchoredPosition = new Vector2(pos.x + deltaX, pos.y);
				}
			}

			if (menu.charPodiums is not null && i < menu.charPodiums.Count) {
				var podium = menu.charPodiums[i];
				if (podium != null && !podium.transform.IsChildOf(cardTr)) {
					var pos = podium.rectTransform.anchoredPosition;
					podium.rectTransform.anchoredPosition = new Vector2(pos.x + deltaX, pos.y);
				}
			}
		}
	}

	private static void LockUi(Image? img) {
		if (img == null) return;

		if (img.TryGetComponent<Button>(out var btn)) btn.interactable = false;

		foreach (var g in img.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
		foreach (var tip in img.GetComponentsInChildren<UITooltip>(true)) Object.Destroy(tip);
	}

	private static string GetRelativePath(Transform root, Transform child) {
		var path = child.name;
		var cur = child.parent;

		while (cur != null && cur != root) {
			path = cur.name + "/" + path;
			cur = cur.parent;
		}

		return path;
	}
}
