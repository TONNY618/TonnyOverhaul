using TMPro;
using UnityEngine.EventSystems;

namespace TonnyOverhaul.Core.Helpers;

public static class InputHelpers {
	public static bool IsTypingInUi() {
		if (ConsoleScript.instance != null && ConsoleScript.instance.active)
			return true;

		if (PlayerCamera.main != null &&
		    ((PlayerCamera.main.recipeFilterField != null && PlayerCamera.main.recipeFilterField.isFocused) ||
		     (PlayerCamera.main.customItemLabel != null && PlayerCamera.main.customItemLabel.isFocused)))
			return true;

		var es = EventSystem.current;
		if (es != null && es.currentSelectedGameObject != null &&
		    es.currentSelectedGameObject.TryGetComponent<TMP_InputField>(out var input) &&
		    input.isFocused)
			return true;

		return false;
	}
}
