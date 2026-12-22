using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CUCoreLib.Helpers;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core.Helpers;

namespace TonnyOverhaul.Core;

[HarmonyPatch]
public static class LocaleExtender {
	private readonly struct PauseQuoteCandidate(string text, int limbIndex = -1, float? amount = null) {
		public readonly string Text = text;
		public readonly int LimbIndex = limbIndex;
		public readonly float? Amount = amount;
	}

	private static readonly Dictionary<string, List<string>> CharLines = new(StringComparer.OrdinalIgnoreCase);
	private static readonly Dictionary<int, Dictionary<string, List<string>>> TraderLines = new();
	private static readonly Dictionary<string, List<string>> PauseQuotes = new(StringComparer.OrdinalIgnoreCase);

	[HarmonyPatch(typeof(Locale), nameof(Locale.LoadLanguage)), HarmonyPostfix]
	private static void LoadLanguagePost() => ApplyToCurrentLang();

	public static void ReloadIfLoaded() {
		if (Locale.currentLang is not null) ApplyToCurrentLang();
	}

	public static void ApplyToCurrentLang() {
		var lang = Locale.currentLang;
		if (lang is null || Plugin.Instance == null) return;

		CharLines.Clear();
		TraderLines.Clear();
		PauseQuotes.Clear();

		var langName = string.IsNullOrWhiteSpace(Locale.currentLangName)
			? "EN"
			: Locale.currentLangName.Trim();

		MergeFile("EN");
		if (!string.Equals(langName, "EN", StringComparison.OrdinalIgnoreCase)) MergeFile(langName);

		SyncCharSlot(lang);
	}

	public static bool TryGetLocalBody(out Body? body) {
		if (CUCoreUtils.TryGetBody(out var local) && local != null && local.IsTonny()) {
			body = local;
			return true;
		}

		body = null;
		return false;
	}

	public static bool TryResolveCharLines(string? key, int chr, out List<string> lines) {
		lines = null!;
		if (string.IsNullOrWhiteSpace(key)) return false;

		key = key!.Trim();

		if (chr == ToIdentity.CharType) {
			if (CharLines.TryGetValue(key, out var customLines) && customLines.Count > 0) {
				lines = [.. customLines];
				return true;
			}

			var otherKey = "to" + key;
			var other = Locale.GetOther(otherKey);
			if (!string.IsNullOrWhiteSpace(other) && other != otherKey) {
				lines = [other];
				return true;
			}

			var lang = Locale.currentLang;
			if (lang?.character is {Length: > 0} && lang.character[0] is not null &&
			    lang.character[0].TryGetValue(key, out var expLines) && expLines is {Count: > 0}) {
				lines = [.. expLines];
				return true;
			}

			return false;
		}

		if (TryGetLocalBody(out _) && TraderLines.TryGetValue(chr, out var traderDict) &&
		    traderDict.TryGetValue(key, out var traderLines) && traderLines.Count > 0) {
			lines = [.. traderLines];
			return true;
		}

		return false;
	}

	public static bool TryGetPauseQuote(string? type, out string quote) {
		quote = "";
		if (!TryGetLocalBody(out var body) || body == null) return false;

		var status = body.GetStatus<ToStatus>();
		var key = string.IsNullOrWhiteSpace(type) ? "normal" : type!.Trim();

		if (!body.conscious) {
			var envKey = IsEnviCritical(body, status)
				? "unconsciousCritical"
				: "unconsciousSafe";

			if ((!body.sleeping || envKey == "unconsciousCritical") && PauseQuotes.TryGetValue(envKey, out var unconsciousPool) &&
			    unconsciousPool.Count > 0) {
				quote = LocaleFormat.Format(unconsciousPool.PickRandom());
				return true;
			}
		}

		var candidates = new List<PauseQuoteCandidate>();

		if (PauseQuotes.TryGetValue(key, out var exactPool) && exactPool.Count > 0)
			AddPool(candidates, exactPool);
		else if (PauseQuotes.TryGetValue("normal", out var normalPool) && normalPool.Count > 0)
			AddPool(candidates, normalPool);

		if (string.Equals(key, "normal", StringComparison.OrdinalIgnoreCase)) {
			if (WorldGeneration.world != null) TryAddPool(WorldGeneration.unchipped ? "unchipped" : "chipped");

			var line = RadiationLine.line;
			if (line != null && line.active) TryAddPool("empActive");

			if (status.LastBreachMl > 0f && status.LastBreachIndex >= 0 &&
			    PauseQuotes.TryGetValue("cryoliteBreach", out var cryoPool))
				AddPool(candidates, cryoPool, status.LastBreachIndex, status.LastBreachMl);
		}

		if (candidates.Count == 0) return false;

		var picked = candidates.PickRandom();
		quote = LocaleFormat.Format(picked.Text, body, picked.LimbIndex, picked.Amount);
		return true;

		void TryAddPool(string poolKey) {
			if (PauseQuotes.TryGetValue(poolKey, out var pool)) AddPool(candidates, pool);
		}
	}

	private static void AddPool(List<PauseQuoteCandidate> target, List<string> pool, int limbIndex = -1, float? amount = null) {
		foreach (var line in pool) target.Add(new PauseQuoteCandidate(line, limbIndex, amount));
	}

	private static bool IsEnviCritical(Body body, ToStatus status) {
		if (body.inWater ||
		    body.temperature is < 30f or > 40.5f ||
		    (PlayerCamera.main != null && PlayerCamera.main.irradiateIntensity > 0.1f) ||
		    status.EmpExposure > 0f) return true;
		return false;
	}

	private static void MergeFile(string localeName) {
		var pluginDir = Path.GetDirectoryName(Plugin.Instance.Info.Location);
		if (string.IsNullOrWhiteSpace(pluginDir)) return;

		var filePath = Path.Combine(pluginDir, "Locales", $"Char-{localeName}.json");
		if (!File.Exists(filePath)) return;

		try {
			var root = JObject.Parse(File.ReadAllText(filePath, Encoding.UTF8));

			if (root["character"] is JObject charObj) MergeLineMap(CharLines, charObj);
			if (root["pauseQuotes"] is JObject pauseObj) MergeLineMap(PauseQuotes, pauseObj);

			if (root["traders"] is JObject tradersObj)
				foreach (var prop in tradersObj.Properties()) {
					if (!int.TryParse(prop.Name, out var traderChar) || prop.Value is not JObject traderDictObj) continue;

					if (!TraderLines.TryGetValue(traderChar, out var dict)) {
						dict = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
						TraderLines[traderChar] = dict;
					}

					MergeLineMap(dict, traderDictObj);
				}
		} catch (Exception e) {
			Plugin.Logger.LogWarning($"Failed to load locale {filePath}: {e.Message}");
		}
	}

	private static void MergeLineMap(Dictionary<string, List<string>> target, JObject source) {
		foreach (var prop in source.Properties()) {
			if (string.IsNullOrWhiteSpace(prop.Name) || prop.Value is not JArray arr) continue;

			var lines = new List<string>(arr.Count);
			foreach (var token in arr) {
				var line = token.Value<string>();
				if (!string.IsNullOrWhiteSpace(line)) lines.Add(line!);
			}

			if (lines.Count > 0) target[prop.Name.Trim()] = lines;
		}
	}

	private static void SyncCharSlot(Language lang) {
		const int requiredLength = ToIdentity.CharType + 1;
		if (lang.character is null) {
			lang.character = new Dictionary<string, List<string>>[requiredLength];
		} else if (lang.character.Length < requiredLength) {
			var expanded = new Dictionary<string, List<string>>[requiredLength];
			Array.Copy(lang.character, expanded, lang.character.Length);
			lang.character = expanded;
		}

		for (var i = 0; i < lang.character.Length; i++) lang.character[i] ??= new Dictionary<string, List<string>>();

		var slot = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
		foreach (var kv in CharLines) slot[kv.Key] = [.. kv.Value];
		lang.character[ToIdentity.CharType] = slot;
	}
}
