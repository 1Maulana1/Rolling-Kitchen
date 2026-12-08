using System;
using System.Collections.Generic;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Semua kalimat cerita (pembuka dan penutup) dan petunjuk tombol dialog.
    /// Ada di objek akar prefab Resources/UI/DialogueOverlay; edit di sana.
    /// </summary>
    public class DialogueTeks : MonoBehaviour
    {
        [Serializable]
        public class Baris
        {
            [Tooltip("Nama pembicara. Juga dipakai mencari potret (kolom Speaker di GameArt), mis. Kamu, Ibu.")]
            public string pembicara;
            [TextArea(2, 5)] public string kalimat;

            public Baris() { }
            public Baris(string pembicara, string kalimat) { this.pembicara = pembicara; this.kalimat = kalimat; }
        }

        [Header("Petunjuk tombol di pojok kotak dialog")]
        public string petunjukLanjut = "Klik / E / Spasi: lanjut     Esc: lewati";
        public string petunjukSelesai = "Klik / E / Spasi: selesai";

        [Header("Cerita pembuka (pertama kali masuk Rumah)")]
        [Tooltip("{0} = modal awal, {1} = jumlah hari, {2} = target uang akhir.")]
        public Baris[] pembuka =
        {
            new Baris("Ibu", "Food truck tua di garasi itu akhirnya bisa jalan lagi. Kamu yakin mau meneruskannya?"),
            new Baris("Kamu", "Yakin, Bu! Aku mau jualan tiap hari sampai food truck ini dikenal satu kota."),
            new Baris("Ibu", "Modal kita cuma Rp {0:N0}. Dalam {1} hari, kumpulkan Rp {2:N0}. Kalau tidak, truknya terpaksa dijual."),
            new Baris("Kamu", "Pagi belanja di pasar, siang dan malam berjualan. Siap!"),
            new Baris("Ibu", "Lihat papan target di dinding, dan tidurlah di kasur supaya kemajuanmu tersimpan."),
        };

        [Header("Cerita penutup")]
        [Tooltip("Target tercapai. {0} = uang akhir.")]
        public Baris[] menang =
        {
            new Baris("Ibu", "Rp {0:N0}! Targetnya tercapai. Food truck kita selamat!"),
            new Baris("Kamu", "Pelanggan tetap kita juga makin banyak. Besok kita buka lagi, Bu!"),
        };
        [Tooltip("Uang habis. {0} = uang akhir.")]
        public Baris[] bangkrut =
        {
            new Baris("Kamu", "Uangnya habis... belanja bahan saja sudah tidak cukup."),
            new Baris("Ibu", "Tidak apa-apa. Kita kumpulkan modal lagi, lalu coba sekali lagi."),
        };
        [Tooltip("Target tidak tercapai / terlalu banyak hari gagal. {0} = uang akhir.")]
        public Baris[] kalah =
        {
            new Baris("Ibu", "Targetnya belum tercapai. Truknya harus kita lepas dulu."),
            new Baris("Kamu", "Aku sudah tahu apa yang kurang. Lain kali pasti berhasil."),
        };

        /// <summary>Ubah baris kolom menjadi baris dialog, mengisi {0}, {1}, ... dengan nilai.</summary>
        public static List<DialogueLine> ToLines(Baris[] script, params object[] args)
        {
            var list = new List<DialogueLine>();
            if (script == null) return list;
            foreach (var b in script)
            {
                if (b == null) continue;
                var color = b.pembicara == "Ibu" ? DialogueOverlay.MomColor : DialogueOverlay.MeColor;
                list.Add(new DialogueLine(b.pembicara, Teks.F(b.kalimat, args), color));
            }
            return list;
        }
    }
}
