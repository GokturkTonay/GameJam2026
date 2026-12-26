using UnityEngine;

/// Bulmaca çözülünce E ile çekilir ve kapıyı açar.
public class Lever : Interactable
{
    public PlatePuzzle puzzle;
    public Door door;
    public SpriteRenderer handle;
    public bool Pulled { get; private set; }
    bool Ready { get { return puzzle == null || puzzle.Current == PlatePuzzle.State.Solved; } }

    public override string Prompt { get { return "Kolu çek"; } }
    public override bool CanUse(Player p) { return !Pulled; }

    public override void Use(Player p)
    {
        if (!Ready) { GameManager.Instance.ShowHint("Kol kilitli. Sembollü plakalara bağlı olmalı."); return; }
        Pulled = true;
        if (handle != null) handle.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
        door.Open();
        GameManager.Instance.ShowHint("Parmaklık açıldı!");
    }

    void Update()
    {
        if (handle != null) handle.color = Ready ? new Color(0.3f, 0.9f, 0.4f) : new Color(0.9f, 0.2f, 0.2f);
    }
}
