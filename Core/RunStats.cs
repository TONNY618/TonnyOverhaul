namespace TonnyOverhaul.Core;

public static class RunStats {
	public static int LampsEaten;
	public static int MinesTriggered;

	public static void Reset() {
		LampsEaten = 0;
		MinesTriggered = 0;
	}
}
