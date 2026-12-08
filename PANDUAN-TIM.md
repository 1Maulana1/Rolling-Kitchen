# Panduan Tim Rolling Kitchen

Panduan singkat untuk anggota tim yang baru ikut mengerjakan proyek ini.

## 1. Yang perlu dipasang

| Alat | Versi | Catatan |
|---|---|---|
| **Unity Editor** | **6000.6.3f1** (Unity 6.6) | Wajib versi ini, pasang lewat Unity Hub. Versi lain akan mengubah (upgrade) proyek dan merusak file teman setim. |
| Modul Unity | Windows Build Support | Dicentang saat memasang Unity di Hub. |
| **Git** | terbaru | https://git-scm.com. Juga dibutuhkan Unity untuk mengunduh paket MCP. |
| Editor kode | Visual Studio / Rider / VS Code | Bebas. |
| Claude Code (opsional) | | Hanya kalau mau dibantu AI langsung di Unity. Lihat [SETUP-MCP.md](SETUP-MCP.md). |

Cara memasang versi yang tepat: buka **Unity Hub > Installs > Install Editor > Archive**, lalu cari
`6000.6.3f1`. Kalau tidak muncul, buka https://unity.com/releases/editor/archive.

## 2. Membuka proyek pertama kali

1. Clone repo:
   ```powershell
   git clone https://github.com/1Maulana1/Rolling-Kitchen.git
   ```
2. Unity Hub > **Add > Add project from disk** > pilih folder `Rolling-Kitchen`.
3. Pastikan kolom Editor Version menunjukkan **6000.6.3f1**, lalu buka.
4. Pembukaan pertama memakan waktu lama (5–15 menit) karena Unity membuat folder `Library`. Tunggu sampai selesai.
5. Buka scene **Assets/Scenes/TitleScreen**, lalu tekan **Play**. Game harus selalu dimainkan mulai dari TitleScreen.

Data simpanan (3 slot) ada di `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Rolling Kitchen\save_slot1.json` dst.
Hapus file itu kalau ingin mulai dari awal.

## 3. Isi proyek

| Folder | Isi |
|---|---|
| `Assets/Scenes` | 5 scene game: TitleScreen, Rumah, Pasar, FoodTruck, Rekap. (`SampleScene` tidak dipakai.) |
| `Assets/Scripts/Core` | Logika game: GameManager, simpan/muat, inventaris, pasar, Food Truck, suara. |
| `Assets/Scripts/UI` | Semua tampilan: HUD, rak, panel, layar Eksperimen, Rekap, menu. |
| `Assets/Scripts/Data` | Bentuk data bahan, resep, pelanggan, level. |
| `Assets/Scripts/Editor` | Menu **Rolling Kitchen** di Unity (pembangun scene, impor otomatis). |
| `Assets/Data` | Isi data: `Ingredients` (bahan) dan `Recipes` (resep). |
| `Assets/Resources` | Aset pusat yang dibaca game: `ItemDatabase`, `Levels`, `GameArt` (gambar UI), `AudioLibrary` (suara), `UI/` (prefab panel). |
| `Assets/Art` | Gambar game (ikon, pelanggan, latar, tombol). Lihat [Assets/Art/CARA-MENGGANTI-GAMBAR.md](Assets/Art/CARA-MENGGANTI-GAMBAR.md). |
| `Assets/Audio` | Musik (`BGM`) dan efek suara (`SFX`). |
| `Art/`, `ArtSource/` | Gambar contoh dan file mentah, **tidak** dipakai game. |

Alur satu hari dalam game: **Pagi** (Rumah, lalu belanja di Pasar) > **Siang–Sore** (pilih operasional
Food Truck atau Eksperimen Dapur) > **Malam** (servis Food Truck) > **Rekap**.

## 4. Alur kerja Git

Setiap mulai kerja:

```powershell
git pull
```

Setelah selesai:

```powershell
git add -A
```

```powershell
git commit -m "Jelaskan apa yang diubah"
```

```powershell
git push
```

Aturan penting:

- **Selalu `git pull` sebelum membuka Unity**, dan tutup Unity sebelum pull kalau ada perubahan scene.
- **Jangan mengedit scene yang sama bersamaan dengan orang lain.** File scene (`.unity`) dan prefab
  sulit digabung kalau bentrok. Kabari di grup sebelum mengedit scene, mis. "aku pegang FoodTruck".
- **File `.meta` selalu ikut di-commit** bersama file aslinya. Tanpa `.meta`, referensi gambar/suara putus.
- **Jangan commit** `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Captures/`, atau build game.
  Sebagian besar sudah diatur `.gitignore`; cek `git status` sebelum commit.
- Pesan commit pakai Bahasa Indonesia, singkat, menjelaskan apa yang berubah.
- Kalau terjadi konflik di file scene, jangan asal pilih. Tanyakan dulu ke pemilik perubahan lain.

## 5. Mengerjakan bagian masing-masing

### Gambar (artist)
Ikuti [Assets/Art/CARA-MENGGANTI-GAMBAR.md](Assets/Art/CARA-MENGGANTI-GAMBAR.md). Ringkasnya:
- Simpan PNG di `Assets/Art/...`. Otomatis diimpor sebagai pixel art (tajam, tanpa blur).
- Skala: 1 piksel gambar = 4 piksel layar. Ukuran layar dasar 480 x 270.
- Ikon bahan/masakan diisi di kolom **Icon** pada aset `Assets/Data/Ingredients` dan `Assets/Data/Recipes`.
- Tombol, panel, pelanggan, latar Rekap, dan layar Eksperimen diisi lewat menu **Rolling Kitchen > Gambar UI (Game Art)**.
- Cara termudah mengganti gambar yang sudah ada: **timpa file PNG dengan nama yang sama**.

### Suara (sound)
- File ada di `Assets/Audio/BGM` dan `Assets/Audio/SFX/...`. Musik dan suasana otomatis di-stream; efek pendek dimuat langsung.
- Semua suara dipasang di **`Assets/Resources/AudioLibrary`**. Klik aset itu, lalu seret klip ke kolom yang sesuai
  (mis. Klik, Hover, Uang Masuk, Pelanggan Senang). Satu kolom boleh berisi beberapa klip; game memilih acak.
- Mengganti suara: timpa file dengan nama sama, atau tukar klip di AudioLibrary.
- Menambah **jenis** suara baru (yang belum ada kolomnya) perlu mengubah kode (`AudioLibrary.cs` dan tempat suaranya diputar).
- Volume musik dan efek mengikuti pengaturan di menu Options.

### Data resep dan bahan (game design)
- Klik aset di `Assets/Data/Ingredients` atau `Assets/Data/Recipes` untuk mengubah harga, bahan, alat masak, waktu masak.
- Resep baru: klik kanan di `Assets/Data/Recipes` > **Create > Rolling Kitchen > Recipe** (bahan: **Ingredient** di `Ingredients`), isi datanya,
  lalu jalankan menu **Rolling Kitchen > Update Item Database** supaya game mengenalinya.
- Resep spesial (dibuka lewat Eksperimen) dicentang **Is Special**. Aturannya: maksimal 3 bahan,
  kombinasi bahan + alat tidak boleh sama dengan resep biasa, harga lebih tinggi.
- Pengaturan per hari (target, pelanggan, dll.) ada di `Assets/Resources/Levels`.

### Tata letak UI
Semua UI adalah Canvas + TextMeshPro biasa, jadi bisa digeser dan diubah langsung:
- UI di dalam scene (HUD, rak, pelanggan, Rekap, Eksperimen, Title): buka scene-nya, edit di Hierarchy, Save.
- Panel yang muncul di semua scene ada di `Assets/Resources/UI` (PauseMenu, OptionsMenu, InfoPanel,
  DialogueOverlay, SceneGuide, ToolShop, ActivityChoice). Klik dua kali prefab-nya untuk mengedit.
- Font: **Pixelify Sans** (`Assets/Fonts/PixelifySans`). Angka 0-9 sengaja diambil dari **Press Start 2P**
  karena angka 5 di Pixelify Sans mirip huruf S (penting untuk harga, stok, waktu).
  Kalau ada teks yang fontnya salah, jalankan **Rolling Kitchen > Terapkan Font Pixelify Sans**.
- Besar semua teks diatur sekaligus lewat `FaceScale` di `Assets/Scripts/Editor/ApplyPixelFont.cs`
  (sekarang 1,3). Ubah angkanya lalu jalankan menu di atas. Jangan buat teks lebih kecil dari ukuran 14
  (Auto Size > Min): pemain yang lebih tua sulit membacanya.

### Teks dan kalimat (semua tulisan untuk pemain)
Semua tulisan yang dilihat pemain bisa diganti dari Inspector, tanpa membuka kode. Cari bagian **Teks** di komponennya.

| Tulisan | Tempatnya |
|---|---|
| Tulisan "E: ..." di atas kasur, pintu, dapur, buku resep, papan target, pedagang | Objeknya di scene Rumah / Pasar (komponen Bed, Door, Kitchen Station, Recipe Book Stand, Target Board, Vendor) |
| Isi papan target dan buku resep | Komponen Target Board / Recipe Book Stand di scene Rumah |
| Nama pedagang dan papan lapak | Komponen Pasar Zone di tiap lapak (scene Pasar) |
| Toko Alat | Komponen Tool Shop (scene Pasar); judul dan penjelasan di prefab `Resources/UI/ToolShop` |
| Panel pedagang, kalimat petunjuk pedagang | Komponen Market View (scene Pasar), baris dagangan di prefab `Assets/Prefabs/MarketRow` |
| HUD (hari, fase, uang, poin) | Komponen Hud View di tiap scene |
| Food Truck: pesan, nama pelanggan, tipe, status alat, ringkasan, bisikan pelanggan | Komponen Food Truck Controller, bagian **Teks** (scene FoodTruck) |
| Eksperimen Dapur | Komponen Experiment View (scene Rumah) |
| Rekap harian, hasil akhir, statistik akhir | Komponen Rekap View (scene Rekap) |
| Slot simpan di layar judul | Komponen Title View (scene TitleScreen) |
| Cerita pembuka dan penutup | Prefab `Resources/UI/DialogueOverlay`, komponen **Dialogue Teks** di objek paling atas |
| Petunjuk tutorial dan peringatan bahan basi | Prefab `Resources/UI/SceneGuide`, komponen **Panduan Teks** |
| Kartu pilihan Siang-Sore | Prefab `Resources/UI/ActivityChoice`, komponen **Pilihan Teks** |
| Options, menu jeda, tombol panel info | Prefab `OptionsMenu` (Options Teks), `PauseMenu` (Jeda Teks), `InfoPanel` (Info Teks) |
| Julukan samar bahan di petunjuk resep spesial | Kolom **Hint Phrase** di aset bahan (`Assets/Data/Ingredients`) |
| Judul, tombol, dan tulisan tetap lain | Langsung di objek teks (TextMeshPro) di scene atau prefab |

Aturan menulis:
- `{0}`, `{1}`, ... diganti angka/nama saat main. Arti tiap angka ada di tooltip (arahkan mouse ke nama kolom).
  `{0:N0}` = angka dengan titik ribuan. Boleh dipindah urutannya atau dihapus, tapi jangan salah tulis kurung kurawalnya;
  kalau rusak, tulisan tampil apa adanya dan Console memberi peringatan `[Teks]`.
- Di kalimat petunjuk resep spesial pakai `{dish}` (nama hidangan) dan `{item}` (julukan bahan).
- Tag `<b>`, `<color=#FFD24D>`, `<size=80%>` boleh dipakai. `\n` di kotak teks = tekan Enter.
- Jangan lupa **Save** scene/prefab. Menu Build scene dan "Buat Ulang Prefab UI" mengembalikan tulisan ke bawaan.

### Kode (programmer)
- Namespace semua skrip: `RollingKitchen`. Komentar dan teks game dalam Bahasa Indonesia.
- Satu kelas `MonoBehaviour` per file, nama file = nama kelas (aturan Unity).
- Setelah mengubah kode, cek **Console** tidak ada error merah sebelum commit.
- Input pakai **Input System** baru (`UnityEngine.InputSystem`), bukan `Input.GetKey` lama.
- Tulisan untuk pemain jangan ditulis langsung di kode: jadikan kolom `[SerializeField] string` (atau kolom di
  komponen `...Teks` untuk prefab di `Resources/UI`) dan isi angkanya dengan `Teks.F(kolom, nilai...)`.
  Mengubah nilai awal kolom di kode tidak mengubah scene yang sudah tersimpan; ubah di Inspector.

## 6. Menu Rolling Kitchen di Unity

| Menu | Fungsi |
|---|---|
| Gambar UI (Game Art) | Membuka aset gambar tombol, panel, pelanggan, latar. |
| Update Item Database | Mendaftarkan semua bahan dan resep di `Assets/Data` ke game. **Jalankan setelah menambah resep/bahan.** |
| Terapkan Font Pixelify Sans | Memasang font Pixelify Sans (angka dari Press Start 2P) ke semua teks dan mengatur besarnya. |
| Buat Prefab UI (yang belum ada) | Membuat prefab panel yang hilang. Prefab yang ada tidak disentuh. |
| Buat Ulang Prefab UI (timpa editan) | ⚠️ Mengembalikan semua prefab panel ke bawaan. Editan manual **hilang**. |
| Build Title / Rumah / Pasar UI / Food Truck / Rekap | ⚠️ Membangun ulang satu scene dari kode. Editan manual di scene itu **hilang** (ada konfirmasi dulu). |
| Bangun Ulang Semua Scene | ⚠️ Sama, untuk semua scene sekaligus. |
| Setup Scenes / Create Level Data | Hanya untuk proyek baru; tidak perlu dipakai lagi. |

Menu bertanda ⚠️ hanya dipakai kalau memang ingin mengulang dari nol. Tanyakan tim dulu.

## 7. Kalau bermasalah

| Gejala | Solusi |
|---|---|
| Unity minta upgrade proyek | Versi Unity salah. Tutup tanpa upgrade, pasang **6000.6.3f1**. |
| Banyak error merah setelah `git pull` | Tunggu Unity selesai compile. Kalau tetap, tutup Unity, hapus folder `Library`, buka lagi. |
| Error saat mengunduh `com.coplaydev.unity-mcp` | Git belum terpasang atau tidak ada internet. Pasang Git, buka ulang Unity. |
| Gambar/suara hilang (kotak warna / sunyi) | File `.meta` tidak ikut di-commit, atau file dihapus. Cek `git status` di komputer pengirim. |
| Resep baru tidak muncul di game | Jalankan **Rolling Kitchen > Update Item Database**. |
| Game langsung ke hari tertentu / data aneh | Hapus file simpanan (lihat bagian 2). |
| Waktu tidak berjalan saat jendela Unity tidak aktif | Normal. Klik jendela Game supaya aktif. |
| Konflik saat `git pull` di file `.unity` | Jangan diselesaikan sendiri; bicarakan dengan yang mengubah scene itu. |

## 8. Dokumen lain

- [README.md](README.md): gambaran game.
- [SETUP-MCP.md](SETUP-MCP.md): menyambungkan Claude Code ke Unity (opsional).
- [Assets/Art/CARA-MENGGANTI-GAMBAR.md](Assets/Art/CARA-MENGGANTI-GAMBAR.md): detail memasang gambar.
- Game Design Document (GDD): acuan fitur dan aturan game.
