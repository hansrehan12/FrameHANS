# FrameHANS

**Bahasa Indonesia** · [English](README.en.md)

**Pantau FPS, 1% low, dan beban perangkat saat bermain di Windows.** Tekan **F8** untuk menyembunyikan atau menampilkan overlay sambil terus merekam sesi.

**Windows 11 x64** · C# · .NET 10 · WPF · PresentMon

## Unduh FrameHANS

**[Unduh installer Windows x64 (.exe)](https://github.com/hansrehan12/FrameHANS/releases/download/v1.1.0/FrameHANS-Setup.exe)** · [ZIP portabel](https://github.com/hansrehan12/FrameHANS/releases/download/v1.1.0/FrameHANS-1.1.0-win-x64.zip) · [Rilis dan checksum](https://github.com/hansrehan12/FrameHANS/releases/tag/v1.1.0)

1. Buka **FrameHANS-Setup.exe** dan ikuti petunjuk instalasi. Centang opsi shortcut Desktop jika diinginkan.
2. Buka **FrameHANS** dari menu Start. Aplikasi meminta izin Administrator secara otomatis untuk membaca sensor dan merekam FPS. Setujui permintaan Windows jika kamu memercayai file tersebut. Akun standar memerlukan kredensial administrator.
3. Jalankan game. Tekan **F8** untuk menampilkan atau menyembunyikan overlay.

Kedua paket sudah menyertakan .NET dan PresentMon. Untuk versi portabel, pilih **Extract All**, lalu buka **FrameHANS.exe** dari folder hasil ekstrak. Biarkan **PresentMon.exe** di folder yang sama. Permintaan izin Administrator juga berlaku untuk versi portabel.

**Code → Download ZIP** dan **Source code** hanya berisi kode sumber. Installer dan aplikasi belum ditandatangani secara digital. Untuk menghapus versi terpasang, buka **Settings → Apps → Installed apps → FrameHANS → Uninstall**.

![FPS Viewer dengan grafik frame, pratinjau overlay dan pengaturan posisi](docs/fps-viewer.png)

*Angka di gambar berasal dari animasi uji internal FrameHANS. Performa setiap game dan perangkat bisa berbeda.*

| Tampilan | Kegunaan |
| --- | --- |
| Monitor PC | Bandingkan penggunaan CPU, GPU, RAM, dan aktivitas penyimpanan. |
| FPS Viewer | Lihat grafik 60 detik, pilih proses, lalu atur posisi, ukuran dan kepekatan overlay. |

[Build dari source](#build-dari-source) · [Pemeriksaan lokal](#pemeriksaan-lokal) · [Batasan](#batasan)

## Yang baru di v1.1.0

- **Monitor PC** menampilkan grafik CPU, GPU, dan RAM berdampingan. Tabel penyimpanan memisahkan kapasitas drive dari aktivitas baca dan tulis.
- **Monitor PC** menampilkan FPS saat ini, rata-rata, puncak, dan 1% low setelah rekaman dimulai.
- **FPS Viewer** menampilkan pratinjau overlay dengan data PC saat ini. Coba posisi, ukuran teks, dan kepekatan latar sebelum menampilkannya di game.
- FrameHANS otomatis mendeteksi aplikasi aktif yang memenuhi layar, lalu mulai merekam FPS tanpa memilih proses terlebih dahulu. Pemilihan proses manual masih tersedia.
- Tampilan pembuka menyiapkan data hardware sebelum dashboard digunakan. Ping ke IP atau hostname pilihan bisa diuji manual dan ditampilkan di overlay.
- Pembacaan suhu dan daya CPU dapat memakai sensor PawnIO. Sensor motherboard juga menyediakan daftar kanal kipas yang bisa dipilih.
- **Jendela aplikasi** memakai logo baru dan bilah judul gelap. Gunakan tombol kanan atas untuk meminimalkan, memperbesar, memulihkan ukuran, atau menutup jendela.

## Mulai memakai

1. Buka FrameHANS dari menu Start atau folder portabel. Jika kamu [build dari source](#build-dari-source), buka `app/FrameHANS.exe`. Tunggu beberapa detik sampai penghitung Windows memiliki dua sampel.
2. Jalankan game dan masuk ke area bermain. Pilihan Fullscreen bisa tetap digunakan jika Windows mendukung komposisi overlay pada game itu.
3. Deteksi otomatis siap saat FrameHANS dibuka. Begitu aplikasi aktif memenuhi layar atau dimaksimalkan, FrameHANS mulai memantau FPS. Untuk memilih manual, klik **Muat ulang**, pilih nama aplikasi, lalu klik **Mulai**. Klik **Mulai** dengan pilihan kosong untuk melanjutkan deteksi otomatis setelah menekan Stop.
4. Tekan **F8** atau klik tombol **Overlay** di kanan atas untuk mengubah status overlay. Saat overlay mati, pemantauan FPS tetap berjalan dan overlay tetap tersembunyi saat berganti target. Di **FPS Viewer**, atur isi, posisi, ukuran, dan kepekatan latar.
5. Klik **Stop** untuk menghentikan pemantauan proses saat ini. Deteksi otomatis bisa mulai lagi saat aplikasi lain yang memenuhi layar aktif.

Dalam deteksi otomatis, overlay mengikuti aplikasi aktif yang memenuhi layar. Saat kembali ke dashboard atau desktop, overlay otomatis tersembunyi sampai target yang memenuhi layar aktif.

Tombol **−** meminimalkan FrameHANS ke taskbar. Tombol **×** menghentikan pemantauan dan menutup aplikasi.

### Fullscreen

Tab **FPS Viewer** menampilkan mode presentasi yang dilaporkan PresentMon. FrameHANS memeriksa urutan jendela saat game aktif dan mengembalikan jendela overlay ke depan tanpa mengambil fokus. Aplikasi tidak mengubah mode layar game atau menyisipkan kode ke proses game.

Pilihan Fullscreen dalam menu game dapat memakai beberapa jalur tampilan Windows. Dalam mode eksklusif seperti `Hardware: Legacy Flip`, overlay eksternal bisa tertutup meskipun pencatatan FPS tetap berjalan. Ikuti aturan game dan anti-cheat yang berlaku.

## Membaca hasil

- **Ping** mengukur latensi ICMP ke IP atau hostname yang dimasukkan saat tombol **Uji ping** ditekan. Centang **Tampilkan ping** di **FPS Viewer** untuk menambahkan hasil terakhir ke overlay. Timeout berarti probe tidak mendapat balasan tepat waktu.

- FPS menghitung panggilan present dari satu proses dan satu swap chain aktif. Frame yang terlihat pada monitor bisa berbeda. Puncak dan minimum berasal dari interval satu detik penuh. Refresh rate tidak dipakai untuk menghitung FPS.
- Rata-rata memakai jumlah interval dibagi total durasi interval. 1% low memakai 1000 dibagi rata-rata 1% interval terlama dalam milidetik. Jumlah sampel dibulatkan ke atas. Nilai muncul setelah 100 frame. Grafik waktu antar-frame menampilkan sampel terakhir tiap detik dan dapat melewatkan lonjakan singkat.
- Gunakan rute, resolusi dan durasi yang sama saat membandingkan kualitas grafis. Catat VSync dan pembatas FPS. FrameHANS tidak mengubah pengaturan game.
- CPU, GPU, RAM dan disk mencakup seluruh PC. GPU memakai mesin tersibuk pada adapter dengan alokasi dedicated terbesar. Pada sistem multi-GPU identitas sensor dapat berbeda dari adapter yang digunakan game. Frekuensi CPU dapat berasal dari Windows jika sensor clock tidak tersedia.
- Disk menunjukkan ruang terpakai, waktu aktif, baca dan tulis. Kapasitas dan laju menggunakan pembagi biner. Cache berasal dari penghitung Cache Bytes Windows.
- Tanda — berarti data belum tersedia atau sensor tidak didukung. Pada Ryzen 5 5600, suhu dan daya dapat dibaca melalui PawnIO saat FrameHANS dijalankan sebagai Administrator. Ketersediaan sensor berbeda antarperangkat. Kanal Fan #2 pada PC uji belum dipastikan sebagai kipas CPU; pilih kanal yang sesuai di pengaturan sensor.

## Build dari source

Gunakan Windows x64, PowerShell dan .NET 10 SDK. Jalankan dari folder proyek.

~~~powershell
.\build.ps1
.\app\FrameHANS.exe
~~~

Script mengambil PresentMon 2.6.1 x64 dari rilis resmi jika belum tersedia, memeriksa SHA-256 lalu memulihkan dependensi NuGet berdasarkan packages.lock.json. Unduhan pertama memerlukan internet. Output membutuhkan .NET 10 Desktop Runtime x64. Tutup aplikasi sebelum build ulang.

## Pemeriksaan lokal

Tutup aplikasi lalu jalankan `app\FrameHANS.exe --check` untuk menguji pembacaan FPS dengan animasi WPF internal. Overlay akan muncul sementara dan jendela akan mengecil, kembali, lalu menutup sendiri. Hasil FPS ini hanya berlaku untuk animasi uji.

FrameHANS menyimpan hasil pemeriksaan di samping EXE. Berkas `check.txt` berisi statistik pengujian. Gambar `idle.png`, `check.png`, `viewer.png`, dan `narrow.png` memperlihatkan tampilan pada setiap tahap. Pengaturan overlay tersimpan di `settings.json`. Semua berkas ini tetap lokal.

## Batasan

Deteksi otomatis memakai ukuran dan fokus jendela. Browser dan aplikasi desktop dapat dipantau jika mengirim frame grafis. Untuk browser multi-proses, pembacaan bisa mencakup frame dari jendela lain milik browser yang sama. Jika frame tidak muncul, cek nama proses, pastikan game aktif dan periksa hak akses ETW untuk Performance Log Users. Game tertentu, fullscreen eksklusif dan proses dengan izin berbeda bisa membatasi pemantauan. Overlay memakai jendela terpisah tanpa injeksi. Kompatibilitas game perlu diuji satu per satu.

## Komponen

- [Intel PresentMon](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1) untuk event frame ETW. Pemberitahuan lisensi ada di folder tools.
- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) untuk sensor opsional, berlisensi MPL 2.0.
- Windows Performance Counters dan GlobalMemoryStatusEx untuk data sistem.
