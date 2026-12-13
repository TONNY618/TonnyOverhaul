namespace TonnyOverhaul.Core;

public abstract class FeatureModule {
	public virtual int Priority => 0; // Higher priority runs first
	public virtual void RegisterNet() {}
	public virtual void Register() {}
}
