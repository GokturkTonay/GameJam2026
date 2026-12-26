using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Art klasöründeki dilimlenmiş çizimlerin listesi. "Oyun > Çizim listesini yenile" doldurur, Art.Named adıyla bulur.
    public class ArtSet : ScriptableObject
    {
        public List<Sprite> sprites = new List<Sprite>();
    }
}
