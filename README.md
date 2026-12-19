# FrameHANS

Monitor FPS dan hardware lokal untuk Windows 11 x64. Aplikasi desktop ini memakai C#, .NET 10 dan WPF. Tidak perlu Python, akun, atau internet saat memantau.

## Mulai memakai

1. Buka `app/FrameHANS.exe`. Biarkan file pendamping di folder yang sama. Tunggu beberapa detik sampai penghitung Windows memiliki dua sampel.
2. Jalankan game dalam mode jendela atau borderless. Masuk ke area bermain.
3. Klik **Muat ulang**, pilih proses game berdasarkan nama dan PID, lalu klik **Mulai**. Hindari memilih launcher.
4. Tekan **F8** untuk menampilkan atau menyembunyikan overlay. Di **FPS Viewer**, pilih FPS saja, Ringkas atau Detail. Atur posisi, ukuran dan kepekatan latar.
5. Klik **Stop**, buka **Sesi FPS** dan pilih **Ekspor CSV** untuk menyimpan ringkasan. Sesi baru mengganti data sebelumnya.

Jika tombol F8 dipakai aplikasi lain, gunakan tombol overlay di kanan atas. Overlay menempel di layar utama dan dapat terlihat di atas aplikasi lain. Sembunyikan sebelum membagikan layar.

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

Tutup aplikasi lalu jalankan `app\FrameHANS.exe --check` untuk menguji pembacaan FPS dengan animasi WPF internal. Overlay muncul sementara. Hasil check.txt dan check.png hanya disimpan lokal. Tes ini menguji pencatatan frame dan tidak mengukur kemampuan game. Pengaturan overlay tersimpan di settings.json di samping EXE. Tidak ada unggahan otomatis.

## Batasan

Pemilihan proses terbatas pada aplikasi berjendela. Jika frame tidak muncul, cek PID, pastikan game aktif dan periksa hak akses ETW untuk Performance Log Users. Game tertentu, fullscreen eksklusif dan proses dengan izin berbeda bisa membatasi pemantauan. Overlay memakai jendela terpisah tanpa injeksi. Kompatibilitas game perlu diuji satu per satu.

## Komponen

- [Intel PresentMon](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1) untuk event frame ETW. Pemberitahuan lisensi ada di folder tools.
- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) untuk sensor opsional, berlisensi MPL 2.0.
- Windows Performance Counters dan GlobalMemoryStatusEx untuk data sistem.
