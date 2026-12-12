using System.Collections.Generic;
using UnityEngine;

namespace TonnyOverhaul.Core.Net;

public static class NetSpatial {
	public static T? FindNearest<T>(Vector2 pos, List<T> list, float maxDist = 1.5f) where T : MonoBehaviour {
		T? best = null;
		var bestSq = maxDist * maxDist;

		foreach (var obj in list) {
			if (obj == null) continue;

			var sq = ((Vector2) obj.transform.position - pos).sqrMagnitude;
			if (sq <= bestSq) {
				bestSq = sq;
				best = obj;
			}
		}

		return best;
	}
}
