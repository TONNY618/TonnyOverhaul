using System.Collections.Generic;
using System.IO;
using CUCoreLib.Helpers;
using TonnyOverhaul.Core.Net;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TonnyOverhaul.Features.Cybernetics;

public sealed class HydroMinigame : BandageMinigame {
	private const float NetSyncInterval = 0.15f;

	private static Sprite? _boltSprite;
	private static Gradient? _boltGradient;

	private float _pendingNetRepair;
	private float _lastNetSyncTime;

	public HydroMinigame(OnBandageUse use, Color clr, Limb limb) : base(use, clr, limb) {}

	public override void Start() {
		base.Start();
		_lastNetSyncTime = Time.unscaledTime;
		if (bleedSprite == null) return;

		ApplyVisuals();
	}

	public override void Update(List<RaycastResult> uiCasts) {
		if (limb == null || limb.dismembered || game.currentItem == null || game.currentItem.condition <= 0f) {
			FlushPendingRepair();
			game.EndMinigame();
			return;
		}

		base.Update(uiCasts);
		ApplyVisuals();

		if (_pendingNetRepair > 0f && Time.unscaledTime - _lastNetSyncTime >= NetSyncInterval) FlushPendingRepair();
	}

	internal void QueueNetRepair(float delta, bool forceFlush = false) {
		if (delta > 0f) _pendingNetRepair += delta;

		if (_pendingNetRepair > 0f && (forceFlush || Time.unscaledTime - _lastNetSyncTime >= NetSyncInterval))
			FlushPendingRepair();
	}

	internal void FlushPendingRepair() {
		if (_pendingNetRepair <= 0f) return;

		var delta = _pendingNetRepair;
		_pendingNetRepair = 0f;
		_lastNetSyncTime = Time.unscaledTime;

		HydroNet.SendSkinRepair(limb, delta);
	}

	private void ApplyVisuals() {
		if (bleedSprite == null) return;

		var damage = Mathf.Clamp01((100f - limb.skinHealth) * 0.01f);
		bleedSprite.enabled = damage > 0.001f;
		if (!bleedSprite.enabled) return;

		var bolt = GetBoltSprite();
		if (bolt != null) {
			bleedSprite.sprite = bolt;
			bleedSprite.SetNativeSize();
		}

		bleedSprite.color = GetBoltGradient().Evaluate(damage);
	}

	private static Gradient GetBoltGradient() {
		if (_boltGradient is not null) return _boltGradient;

		_boltGradient = new Gradient();
		_boltGradient.SetKeys([
				new GradientColorKey(new Color(0.5f, 0.5f, 0.5f), 0f),
				new GradientColorKey(Color.white, 0.4f),
				new GradientColorKey(new Color(1f, 0.5f, 0f), 1f),
			], [
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(1f, 1f),
			]
		);

		return _boltGradient;
	}

	private static Sprite? GetBoltSprite() {
		if (_boltSprite != null) return _boltSprite;

		var pluginDir = Path.GetDirectoryName(Plugin.Instance.Info.Location);
		var spritePath = pluginDir is not null
			? Path.Combine(pluginDir, "Assets", "Sprites", "UI", "HydroBolt.png")
			: "";

		if (!string.IsNullOrEmpty(spritePath) && File.Exists(spritePath)) {
			var loaded = AssetLoader.LoadSpriteFromFile(spritePath, 100f);
			if (loaded != null) _boltSprite = loaded;
		}

		return _boltSprite;
	}

	internal static void StartMinigame(Limb limb, Item? item, Color wrapColor, float repairPerWrap, float maxRepair) {
		if (item == null || item.condition <= 0f || limb.dismembered ||
		    MinigameBase.main == null || MinigameBase.main.currentMinigame) return;

		limb.CreateTemporarySprite(Resources.Load<Sprite>("Special/bandageWrap"), 0f, wrapColor, scaleLimb: true);
		MinigameBase.main.StartMinigame(new HydroMinigame(normalAngle => {
			if (item.condition <= 0f) return;

			var cost = Mathf.Min(item.condition, normalAngle * (repairPerWrap / maxRepair));
			if (cost <= 0f) return;

			var delta = cost * maxRepair;
			item.condition = Mathf.Clamp01(item.condition - cost);
			limb.skinHealth = Mathf.Clamp(limb.skinHealth + delta, 0f, 100f);

			if (!NetPlayers.IsAuthority && MinigameBase.main.currentMinigame is HydroMinigame hydro) {
				var forceFlush = limb.skinHealth >= 100f || item.condition <= 0f;
				hydro.QueueNetRepair(delta, forceFlush);
			}
		}, wrapColor, limb), item);
	}
}
