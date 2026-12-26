using UnityEngine;

/// İçine girilen eşya: fıçı, saman arabası, dolap.
public class HideObject : Interactable
{
    public string label = "Fıçı";
    public override string Prompt { get { return label + ": saklan"; } }
    public override bool CanUse(Player p) { return p.Grounded && !Guard.AnyoneSees(); }
    public override void Use(Player p) { p.EnterHide(this); }
}
