# FrameHANS v1.1.0

Monitor FPS dan hardware lokal untuk Windows 11 x64. Aplikasi desktop ini memakai C#, .NET 10 dan WPF. Tidak perlu Python, akun, atau internet saat memantau.

## Yang baru di v1.1.0

- **Monitor PC** menampilkan grafik CPU, GPU, dan RAM berdampingan. Tabel penyimpanan memisahkan kapasitas drive dari aktivitas baca dan tulis.
- **Sesi FPS** menampilkan FPS saat ini, rata-rata, puncak, dan 1% low setelah rekaman dimulai. Grafik waktu antar-frame membantu melihat kapan gerakan mulai tersendat.
- **FPS Viewer** menampilkan pratinjau overlay dengan data PC saat ini. Coba posisi, ukuran teks, dan kepekatan latar sebelum menampilkannya di game.
- **Jendela aplikasi** memakai logo baru dan bilah judul gelap. Gunakan tombol kanan atas untuk meminimalkan, memperbesar, memulihkan ukuran, atau menutup jendela.

## Mulai memakai

Jika baru mengunduh kode dari GitHub, ikuti [langkah build](#build-dari-source) untuk membuat aplikasi terlebih dahulu.

1. Buka `app/FrameHANS.exe`. Biarkan file pendamping di folder yang sama. Tunggu beberapa detik sampai penghitung Windows memiliki dua sampel.
2. Jalankan game dan masuk ke area bermain. Pilihan Fullscreen bisa tetap digunakan jika Windows mendukung komposisi overlay pada game itu.
3. Klik **Muat ulang**, pilih proses game berdasarkan nama dan PID, lalu klik **Mulai**. Hindari memilih launcher.
4. Tekan **F8** untuk menampilkan atau menyembunyikan overlay. Di **FPS Viewer**, pilih FPS saja, Ringkas atau Detail. Atur posisi, ukuran dan kepekatan latar.
5. Klik **Stop**, buka **Sesi FPS** dan pilih **Ekspor CSV** untuk menyimpan ringkasan. Sesi baru mengganti data sebelumnya.

Jika tombol F8 dipakai aplikasi lain, gunakan tombol overlay di kanan atas. Saat game yang direkam aktif dan memenuhi layar, overlay mengikuti monitor game. Saat berpindah aplikasi, overlay dapat terlihat di desktop. Sembunyikan sebelum membagikan layar.

### Fullscreen

Tab **FPS Viewer** menampilkan mode presentasi yang dilaporkan PresentMon. FrameHANS memeriksa urutan jendela saat game aktif dan mengembalikan jendela overlay ke depan tanpa mengambil fokus. Aplikasi tidak mengubah mode layar game atau menyisipkan kode ke proses game.

Pilihan Fullscreen dalam menu game dapat memakai beberapa jalur tampilan Windows. Dalam mode eksklusif seperti `Hardware: Legacy Flip`, overlay eksternal bisa tertutup meskipun pencatatan FPS tetap berjalan. Ikuti aturan game dan anti-cheat yang berlaku.

## Membaca hasil

- FPS menghitung panggilan present dari satu proses dan satu swap chain aktif. Frame yang terlihat pada monitor bisa berbeda. Puncak dan minimum berasal dari interval satu detik penuh. Refresh rate tidak dipakai untuk menghitung FPS.
- Rata-rata memakai jumlah interval dibagi total durasi interval. 1% low memakai 1000 dibagi rata-rata 1% interval terlama dalam milidetik. Jumlah sampel dibulatkan ke atas. Nilai muncul setelah 100 frame. Grafik waktu antar-frame menampilkan sampel terakhir tiap detik dan dapat melewatkan lonjakan singkat.
- Gunakan rute, resolusi dan durasi yang sama saat membandingkan kualitas grafis. Catat VSync dan pembatas FPS. FrameHANS tidak mengubah pengaturan game.
- CPU, GPU, RAM dan disk mencakup seluruh PC. GPU memakai mesin tersibuk pada adapter dengan alokasi dedicated terbesar. Pada sistem multi-GPU identitas sensor dapat berbeda dari adapter yang digunakan game. Frekuensi CPU dapat berasal dari Windows jika sensor clock tidak tersedia.
- Disk menunjukkan ruang terpakai, waktu aktif, baca dan tulis. Kapasitas dan laju menggunakan pembagi biner. Cache berasal dari penghitung Cache Bytes Windows.
- Tanda — berarti data belum tersedia atau sensor tidak didukung. Pada pengujian lokal Intel Arc A310 LP melaporkan suhu dan daya. Suhu, daya dan kipas Ryzen 5 5600 belum terbaca.

## Build dari source

Gunakan Windows x64, PowerShell dan .NET 10 SDK. Jalankan dari folder proyek.

~~~powershell
.\build.ps1
.\app\FrameHANS.exe
~~~

Script mengambil PresentMon 2.6.1 x64 dari rilis resmi jika belum tersedia, memeriksa SHA-256 lalu memulihkan dependensi NuGet berdasarkan packages.lock.json. Unduhan pertama memerlukan internet. Output membutuhkan .NET 10 Desktop Runtime x64. Tutup aplikasi sebelum build ulang.

## Pemeriksaan lokal

Tutup aplikasi lalu jalankan `app\FrameHANS.exe --check` untuk menguji pembacaan FPS dengan animasi WPF internal. Overlay akan muncul sementara dan jendela akan mengecil, kembali, lalu menutup sendiri. Hasil FPS ini hanya berlaku untuk animasi uji.

FrameHANS menyimpan hasil pemeriksaan di samping EXE. Berkas `check.txt` berisi statistik pengujian. Gambar `idle.png`, `check.png`, `session.png`, `viewer.png`, dan `narrow.png` memperlihatkan tampilan pada setiap tahap. Pengaturan overlay tersimpan di `settings.json`. Semua berkas ini tetap lokal.

## Batasan

Pemilihan proses terbatas pada aplikasi berjendela. Jika frame tidak muncul, cek PID, pastikan game aktif dan periksa hak akses ETW untuk Performance Log Users. Game tertentu, fullscreen eksklusif dan proses dengan izin berbeda bisa membatasi pemantauan. Overlay memakai jendela terpisah tanpa injeksi. Kompatibilitas game perlu diuji satu per satu.

## Komponen

- [Intel PresentMon](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1) untuk event frame ETW. Pemberitahuan lisensi ada di folder tools.
- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) untuk sensor opsional, berlisensi MPL 2.0.
- Windows Performance Counters dan GlobalMemoryStatusEx untuk data sistem.
