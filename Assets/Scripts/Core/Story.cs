using System.Collections.Generic;

namespace RollingKitchen
{
    /// <summary>
    /// Cutscene pembuka dan penutup. Kalimatnya diedit di prefab Resources/UI/DialogueOverlay
    /// (komponen Dialogue Teks di objek akarnya).
    /// </summary>
    public static class Story
    {
        public static List<DialogueLine> Intro(GameManager gm)
        {
            var t = DialogueOverlay.Texts;
            return DialogueTeks.ToLines(t.pembuka, gm.Money, gm.TotalDays, gm.FinalTarget);
        }

        public static List<DialogueLine> Ending(GameManager gm)
        {
            var t = DialogueOverlay.Texts;
            switch (gm.Outcome)
            {
                case GameOutcome.Menang: return DialogueTeks.ToLines(t.menang, gm.Money);
                case GameOutcome.Bangkrut: return DialogueTeks.ToLines(t.bangkrut, gm.Money);
                default: return DialogueTeks.ToLines(t.kalah, gm.Money);
            }
        }
    }
}
