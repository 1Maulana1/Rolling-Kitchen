using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Layar judul: Mulai membuka pilihan 3 slot. Tiap slot bisa Lanjut (bila ada simpanan)
    /// atau Main Baru (menimpa simpanan butuh klik kedua untuk konfirmasi).
    /// </summary>
    public class TitleView : MonoBehaviour
    {
        [Serializable]
        public class SlotRow
        {
            public TMP_Text info;
            public Button continueButton;
            public Button newButton;
            public TMP_Text newLabel;
        }

        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject slotPanel;
        [SerializeField] private SlotRow[] slots = new SlotRow[SaveSystem.SlotCount];

        [Header("Teks (judul dan tombol menu ada langsung di objek teks scene)")]
        [Tooltip("{0} = nomor slot.")]
        [SerializeField, TextArea(1, 3)] private string teksSlotKosong = "<b>Slot {0}</b>\nKosong";
        [Tooltip("{0} = nomor slot, {1} = hari, {2} = fase, {3} = uang, {4} = waktu simpan.")]
        [SerializeField, TextArea(2, 4)] private string teksSlotIsi =
            "<b>Slot {0}</b>   Hari {1} - {2}\nRp {3:N0}   <size=80%>disimpan {4}</size>";
        [Tooltip("Nama fase. Urutan: Pagi, Siang-Sore, Malam.")]
        [SerializeField] private string[] namaFase = { "Pagi", "Siang-Sore", "Malam" };
        [SerializeField] private string teksMainBaru = "Main Baru";
        [Tooltip("Klik pertama pada Main Baru di slot yang sudah berisi.")]
        [SerializeField] private string teksYakinTimpa = "Yakin timpa?";

        private int confirmSlot = -1;

        private void Start()
        {
            Time.timeScale = 1f;
            GameInput.Locked = false;
            CloseSlots();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && slotPanel.activeSelf && !OptionsMenu.OwnsEscape) CloseSlots();
        }

        public void OpenOptions() => OptionsMenu.Open();

        public void OpenSlots()
        {
            confirmSlot = -1;
            Refresh();
            menuPanel.SetActive(false);
            slotPanel.SetActive(true);
        }

        public void CloseSlots()
        {
            slotPanel.SetActive(false);
            menuPanel.SetActive(true);
        }

        public void ContinueSlot(int slot)
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.LoadGame(slot)) { Refresh(); return; }
            SceneLoader.Load(GameScene.Rumah);
        }

        public void NewGameInSlot(int slot)
        {
            // Slot berisi: klik pertama hanya meminta konfirmasi.
            if (SaveSystem.Exists(slot) && confirmSlot != slot)
            {
                confirmSlot = slot;
                Refresh();
                return;
            }
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.NewGame(slot);
            SceneLoader.Load(GameScene.Rumah);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var row = slots[i];
                if (row == null) continue;
                var d = SaveSystem.Read(i);
                row.info.text = d == null
                    ? Teks.F(teksSlotKosong, i + 1)
                    : Teks.F(teksSlotIsi, i + 1, d.day, PhaseName(d.phase), d.money, d.savedAt);
                row.continueButton.interactable = d != null;
                row.newLabel.text = confirmSlot == i ? teksYakinTimpa : teksMainBaru;
            }
        }

        private string PhaseName(GamePhase p)
        {
            int i = (int)p;
            return namaFase != null && i < namaFase.Length && !string.IsNullOrEmpty(namaFase[i]) ? namaFase[i] : p.ToString();
        }
    }
}
