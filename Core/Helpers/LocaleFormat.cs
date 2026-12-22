using System;
using UnityEngine;

namespace TonnyOverhaul.Core.Helpers;

public static class LocaleFormat {
	public static string Format(string? template, Limb? limb = null, float? amount = null) {
		if (string.IsNullOrWhiteSpace(template)) return "";

		var limbName = limb != null ? limb.fullName : null;
		var limbShort = limb != null ? limb.shortName : null;
		return FormatInternal(template!, limbName, limbShort, amount);
	}

	public static string Format(string? template, Body? body, int limbIndex, float? amount = null) {
		if (string.IsNullOrWhiteSpace(template)) return "";

		var limb = ResolveLimb(body, limbIndex);
		var limbName = limb != null ? limb.fullName : limbIndex >= 0 ? "?" : null;
		var limbShort = limb != null ? limb.shortName : limbName;
		return FormatInternal(template!, limbName, limbShort, amount);
	}

	public static string Format(string? template, string? limbName, float? amount = null, string? limbShort = null) {
		if (string.IsNullOrWhiteSpace(template)) return "";

		return FormatInternal(template!, limbName, limbShort ?? limbName, amount);
	}

	public static Limb? ResolveLimb(Body? body, int limbIndex) {
		if (body == null || body.limbs is null || limbIndex < 0 || limbIndex >= body.limbs.Length) return null;

		return body.limbs[limbIndex];
	}

	private static string FormatInternal(string template, string? limbName, string? limbShort, float? amount) {
		var result = template;

		if (result.Contains("{time}")) {
			var span = TimeSpan.FromSeconds(SaveSystem.savedRunTime + Time.timeSinceLevelLoad);
			var formatted = $"{(int) span.TotalHours:D2}:{span.Minutes:D2}:{span.Seconds:D2}.{span.Milliseconds:D3}";
			result = result.Replace("{time}", formatted);
		}

		if (limbName is not null && (result.Contains("{limb}") || result.Contains("{Limb}") || result.Contains("{limbShort}"))) {
			var resolvedShort = string.IsNullOrWhiteSpace(limbShort) ? limbName : limbShort!;

			result = result
				.Replace("{Limb}", limbName)
				.Replace("{limb}", limbName.ToLowerInvariant())
				.Replace("{limbShort}", resolvedShort.ToLowerInvariant());
		}

		if (amount.HasValue && result.Contains("{amount}"))
			result = result.Replace("{amount}", $"{amount.Value:0.#}");

		return result;
	}
}
