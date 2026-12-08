# Cara memasang gambar sendiri

Semua tempat gambar di bawah ini kosong secara bawaan. Selama kosong, game memakai kotak warna,
jadi game tetap bisa dimainkan. Isi satu per satu kapan saja; tidak perlu mengubah kode atau scene.

## 1. Simpan file PNG

Taruh file di dalam `Assets/Art/` (boleh di subfolder, mis. `Assets/Art/UI`, `Assets/Art/Ikon`,
`Assets/Art/Pelanggan`). Gambar baru di sana otomatis diimpor sebagai sprite pixel art
(filter Point, tanpa kompresi), jadi tetap tajam.

Skala: 1 piksel gambar = 4 piksel layar (sama dengan latar 480 x 270).

## 2. Ikon bahan dan masakan

Buka aset di `Assets/Data/Ingredients` (19 bahan) dan `Assets/Data/Recipes` (15 resep),
lalu isi kolom **Icon**. Ukuran yang pas: 24 x 24 piksel (kanvas 28 x 28 boleh, untuk garis tepi).

Ikon langsung dipakai di:
- rak bahan dan wadah Food Truck (kotak teks berganti jadi ikon + jumlah),
- papan pesanan di atas kepala pelanggan, dan ikon hidangan di atas alat masak,
- bar stok di HUD (Rumah dan Pasar),
- layar Eksperimen Dapur (bahan dan resep yang berhasil dibuka).

Bahan yang stoknya habis tetap tampil di rak, tapi meredup.

## 3. Tombol, panel, pelanggan, latar

Menu **Rolling Kitchen > Gambar UI (Game Art)** membuka aset `Assets/Resources/GameArt.asset`.

| Kolom | Dipakai untuk | Saran ukuran |
|---|---|---|
| Button / Button Pressed | Semua tombol | mis. 48 x 16, atur Border (9-slice) |
| Tint Buttons | Centang bila gambar tombol netral (putih/abu): warnanya ikut fungsi tombol | |
| Panel | Jendela pedagang, jeda, Options, Toko Alat, dialog, ringkasan, kartu Rekap | mis. 32 x 32, atur Border |
| Slot | Kotak item: rak, wadah, slot simpan, baris pedagang, slot wajan | mis. 24 x 24, atur Border |
| Customer Sabar / Terburu Buru / Royal / Pemilih | Pelanggan Food Truck per tipe (boleh beberapa gambar per tipe, dipilih acak). Sudah terisi contoh di `Assets/Art/Customers` | sekitar 48 x 96, kaki di bawah |
| Customers | Cadangan untuk tipe yang daftarnya kosong | sama |
| Portraits | Potret per pembicara: isi **Speaker** persis `Kamu`, `Ibu`, `Pedagang Sayur`, `Pedagang Daging`, `Pedagang Ikan`, `Pedagang Bumbu`, `Pemilik Toko Alat`. Dipakai di dialog cerita, di samping panel pedagang, dan di samping Toko Alat. Contoh di `Assets/Art/Characters/Potret` | 48 x 48 |
| Tool Icons / Truck Icon | Ikon di baris Toko Alat (urutan Penggorengan, Panci, Talenan) dan ikon Food Truck. Contoh `Assets/Art/Icons/alat-*.png` | 28 x 28 |
| Rekap Background | Latar layar Rekap | 480 x 270 |
| Star Full / Star Empty | 3 bintang di Rekap | mis. 24 x 24 |
| Experiment Background | Latar layar Eksperimen Dapur | 480 x 270 |
| Experiment Pot | Wajan di tengah layar Eksperimen | mis. 130 x 75 |

Kolom di bawah ini sudah terisi gambar contoh di `Assets/Art/UI` (nama file di kolom kedua).
Kolom yang dikosongkan kembali memakai kotak warna polos.

| Kolom | File contoh: dipakai untuk | Ukuran / Border |
|---|---|---|
| Qte Key | `qte-tombol.png`: tombol keyboard QTE, hurufnya (Q/W/E/R) ditulis di atasnya | 16 x 16, tanpa border |
| Qte Track | `qte-slider.png`: lintasan slider QTE | 12 x 8, border 2 |
| Qte Zone | `qte-zona.png`: zona "pas" di slider | 6 x 6, border 1 |
| Qte Marker | `qte-penanda.png`: penanda yang bergerak di slider | 5 x 12, tanpa border |
| Bar Frame | `bar-bingkai.png`: bingkai bar kesabaran, progres masak, bar poin HUD | 4 x 4, border 1 |
| Bar Fill | `bar-isi.png`: isi bar. Buat putih/abu, warnanya (hijau, kuning, merah) diatur kode | 4 x 4, tanpa border |
| Tool Highlight | `sorotan-alat.png`: bingkai alat yang dipilih, tengahnya transparan | 12 x 12, border 4 |
| Ticket | `tiket.png`: kertas tiket pesanan kanan atas | 16 x 16, border 4 |
| Nameplate | `papan-nama.png`: papan nama + pesanan di atas pelanggan | 12 x 12, border 3 |
| Label Strip | `pita-label.png`: pita gelap status alat, keterangan, pesan, angka jumlah di kotak bahan | 8 x 8, border 3 |
| Tooltip | `tooltip.png`: kotak nama saat ikon disorot / diseret | 10 x 10, border 3 |
| Hud Plate | `hud-papan.png`: papan hari/fase (kiri atas) dan uang (kanan atas) | 16 x 16, border 4 |
| Stock Chip | `stok-kotak.png`: kotak bahan di bar stok. Buat agak terang, kode mewarnainya oranye bila bahan basi besok | 10 x 10, border 3 |
| Hud Star On / Off | `hud-bintang-nyala.png`, `hud-bintang-padam.png`: bintang di bar poin (tercapai / belum) | 8 x 8, tanpa border |

Gambar UI diperbesar 4x di layar (Ui Pixel Scale), jadi 1 piksel PNG = 4 piksel layar.
Tepi bingkai cukup 1 sampai 4 piksel.

**Border (9-slice):** pilih PNG-nya, klik **Sprite Editor**, tarik garis hijau ke tepi bingkai,
lalu Apply. Dengan Border, tombol dan panel bisa melebar tanpa tepinya ikut melar.

## 4. Pemandangan jendela Food Truck (pagi, siang, sore, malam)

Jendela truk menampilkan jalan di luar yang berganti mengikuti jam selama servis.
File-nya `Assets/Art/Backgrounds/jendela-pagi.png`, `jendela-siang.png`, `jendela-sore.png`, `jendela-malam.png`
(semuanya **230 x 158**, tepat sebesar bagian dalam jendela di `bg-food-truck.png`, mulai piksel x 171, y 32).

Di scene FoodTruck: **Canvas > Latar > Pemandangan Jendela** (komponen *Latar Waktu*).

| Kolom | Arti |
|---|---|
| Daftar: Nama / Jam Mulai / Gambar | Tiap waktu dan jam mulainya (Pagi 5, Siang 10, Sore 15, Malam 18). Gambar kosong = latar asli yang terlihat |
| Zona Transisi | Berapa jam gambar lama memudar ke gambar baru sesudah jam mulai (1,5 = jam 10:00 sampai 11:30 pagi memudar ke siang) |
| Jam | Geser untuk melihat tampilan jam tertentu langsung di Scene/Game tanpa main |

Jam berjalan selama servis, diatur di **FoodTruckController > Pemandangan jendela**:
*Jam Servis Siang* (9 sampai 17,5: pagi, siang, lalu sore) dan *Jam Servis Malam* (17,5 sampai 22: sore memudar ke malam).

## Mengganti gambar yang sudah dipasang

Timpa file PNG dengan nama yang sama. Semua yang memakainya ikut berganti.

Papan di dunia juga begitu: `Assets/Art/Props/papan-toko-alat.png` (Pasar, 76 x 14) dan
`Assets/Art/Props/papan-target.png` (Rumah, 40 x 14). Bila file-nya dihapus, builder scene kembali memakai kotak cokelat bertulisan.

## Mengatur tata letak UI di Editor

Semua UI adalah Canvas + TextMeshPro biasa, jadi bisa diatur langsung (posisi, ukuran, warna, font, teks):

- **UI di dalam scene** (HUD, rak, wadah, pelanggan, panel pedagang, Rekap, Eksperimen Dapur, menu Title):
  buka scene-nya, edit di Hierarchy, lalu Save.
- **Panel yang muncul di semua scene** ada sebagai prefab di `Assets/Resources/UI`:
  `PauseMenu`, `OptionsMenu`, `InfoPanel` (papan target, buku resep, ringkasan akhir), `DialogueOverlay`,
  `SceneGuide` (petunjuk di atas layar), `ToolShop`. Klik dua kali untuk mengedit.

Boleh memindah, mengganti nama, dan mengubah tampilan objek apa pun. Jangan menghapus objek yang dipakai kode:
di tiap prefab, komponen **Ui Refs** menunjukkan objek mana saja yang dipakai.

Beberapa isi tetap dibuat kode karena jumlahnya berubah-ubah: kotak bahan di rak/wadah/bar stok,
baris upgrade di Toko Alat, dan baris dagangan pedagang. Wadahnya (posisi, ukuran, grid) tetap bisa diatur.

Menu builder (**Rolling Kitchen > Build ...** dan **Bangun Ulang Semua Scene**) membuat ulang scene dari kode
dan menghapus editan manual. Karena itu builder selalu minta konfirmasi dulu bila scene-nya sudah berisi.
**Buat Prefab UI (yang belum ada)** tidak pernah menimpa prefab yang sudah ada.
