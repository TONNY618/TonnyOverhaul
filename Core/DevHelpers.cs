using System.Collections;
using UnityEngine;

namespace TonnyOverhaul.Core;

public static class DevHelpers {
	private static IEnumerator GiveStartingItemsRoutine(string[] items) {
		yield return new WaitUntil(() => PlayerCamera.main != null && PlayerCamera.main.body != null);

		var player = PlayerCamera.main.body;
		var pos = player.transform.position;

		for (var i = 0; i < items.Length; i++) {
			var go = Utils.Create(items[i], pos, 0f);
			if (go == null) continue;
			var item = go.GetComponent<Item>();
			if (item != null)
				player.PickUpItem(item, i, true);
		}
	}
}
