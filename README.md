# FrameHANS

[Bahasa Indonesia](#bahasa-indonesia) · [English](#english)

## Bahasa Indonesia

**Pantau FPS, 1% low, dan beban perangkat saat bermain di Windows.** Tekan **F8** untuk menyembunyikan atau menampilkan overlay sambil terus merekam sesi.

**Windows 11 x64** · C# · .NET 10 · WPF · PresentMon

### Unduh FrameHANS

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

### Yang baru di v1.1.0

- **Monitor PC** menampilkan grafik CPU, GPU, dan RAM berdampingan. Tabel penyimpanan memisahkan kapasitas drive dari aktivitas baca dan tulis.
- **Monitor PC** menampilkan FPS saat ini, rata-rata, puncak, dan 1% low setelah rekaman dimulai.
- **FPS Viewer** menampilkan pratinjau overlay dengan data PC saat ini. Coba posisi, ukuran teks, dan kepekatan latar sebelum menampilkannya di game.
- FrameHANS otomatis mendeteksi aplikasi aktif yang memenuhi layar, lalu mulai merekam FPS tanpa memilih proses terlebih dahulu. Pemilihan proses manual masih tersedia.
- Tampilan pembuka menyiapkan data hardware sebelum dashboard digunakan. Ping ke IP atau hostname pilihan bisa diuji manual dan ditampilkan di overlay.
- Pembacaan suhu dan daya CPU dapat memakai sensor PawnIO. Sensor motherboard juga menyediakan daftar kanal kipas yang bisa dipilih.
- **Jendela aplikasi** memakai logo baru dan bilah judul gelap. Gunakan tombol kanan atas untuk meminimalkan, memperbesar, memulihkan ukuran, atau menutup jendela.

### Mulai memakai

1. Buka FrameHANS dari menu Start atau folder portabel. Jika kamu [build dari source](#build-dari-source), buka `app/FrameHANS.exe`. Tunggu beberapa detik sampai penghitung Windows memiliki dua sampel.
2. Jalankan game dan masuk ke area bermain. Pilihan Fullscreen bisa tetap digunakan jika Windows mendukung komposisi overlay pada game itu.
3. Deteksi otomatis siap saat FrameHANS dibuka. Begitu aplikasi aktif memenuhi layar atau dimaksimalkan, FrameHANS mulai memantau FPS. Untuk memilih manual, klik **Muat ulang**, pilih nama aplikasi, lalu klik **Mulai**. Klik **Mulai** dengan pilihan kosong untuk melanjutkan deteksi otomatis setelah menekan Stop.
4. Tekan **F8** atau klik tombol **Overlay** di kanan atas untuk mengubah status overlay. Saat overlay mati, pemantauan FPS tetap berjalan dan overlay tetap tersembunyi saat berganti target. Di **FPS Viewer**, atur isi, posisi, ukuran, dan kepekatan latar.
5. Klik **Stop** untuk menghentikan pemantauan proses saat ini. Deteksi otomatis bisa mulai lagi saat aplikasi lain yang memenuhi layar aktif.

Dalam deteksi otomatis, overlay mengikuti aplikasi aktif yang memenuhi layar. Saat kembali ke dashboard atau desktop, overlay otomatis tersembunyi sampai target yang memenuhi layar aktif.

Tombol **−** meminimalkan FrameHANS ke taskbar. Tombol **×** menghentikan pemantauan dan menutup aplikasi.

#### Fullscreen

Tab **FPS Viewer** menampilkan mode presentasi yang dilaporkan PresentMon. FrameHANS memeriksa urutan jendela saat game aktif dan mengembalikan jendela overlay ke depan tanpa mengambil fokus. Aplikasi tidak mengubah mode layar game atau menyisipkan kode ke proses game.

Pilihan Fullscreen dalam menu game dapat memakai beberapa jalur tampilan Windows. Dalam mode eksklusif seperti `Hardware: Legacy Flip`, overlay eksternal bisa tertutup meskipun pencatatan FPS tetap berjalan. Ikuti aturan game dan anti-cheat yang berlaku.

### Membaca hasil

- **Ping** mengukur latensi ICMP ke IP atau hostname yang dimasukkan saat tombol **Uji ping** ditekan. Centang **Tampilkan ping** di **FPS Viewer** untuk menambahkan hasil terakhir ke overlay. Timeout berarti probe tidak mendapat balasan tepat waktu.

- FPS menghitung panggilan present dari satu proses dan satu swap chain aktif. Frame yang terlihat pada monitor bisa berbeda. Puncak dan minimum berasal dari interval satu detik penuh. Refresh rate tidak dipakai untuk menghitung FPS.
- Rata-rata memakai jumlah interval dibagi total durasi interval. 1% low memakai 1000 dibagi rata-rata 1% interval terlama dalam milidetik. Jumlah sampel dibulatkan ke atas. Nilai muncul setelah 100 frame. Grafik waktu antar-frame menampilkan sampel terakhir tiap detik dan dapat melewatkan lonjakan singkat.
- Gunakan rute, resolusi dan durasi yang sama saat membandingkan kualitas grafis. Catat VSync dan pembatas FPS. FrameHANS tidak mengubah pengaturan game.
- CPU, GPU, RAM dan disk mencakup seluruh PC. GPU memakai mesin tersibuk pada adapter dengan alokasi dedicated terbesar. Pada sistem multi-GPU identitas sensor dapat berbeda dari adapter yang digunakan game. Frekuensi CPU dapat berasal dari Windows jika sensor clock tidak tersedia.
- Disk menunjukkan ruang terpakai, waktu aktif, baca dan tulis. Kapasitas dan laju menggunakan pembagi biner. Cache berasal dari penghitung Cache Bytes Windows.
- Tanda — berarti data belum tersedia atau sensor tidak didukung. Pada Ryzen 5 5600, suhu dan daya dapat dibaca melalui PawnIO saat FrameHANS dijalankan sebagai Administrator. Ketersediaan sensor berbeda antarperangkat. Kanal Fan #2 pada PC uji belum dipastikan sebagai kipas CPU; pilih kanal yang sesuai di pengaturan sensor.

### Build dari source

Gunakan Windows x64, PowerShell dan .NET 10 SDK. Jalankan dari folder proyek.

~~~powershell
.\build.ps1
.\app\FrameHANS.exe
~~~

Script mengambil PresentMon 2.6.1 x64 dari rilis resmi jika belum tersedia, memeriksa SHA-256 lalu memulihkan dependensi NuGet berdasarkan packages.lock.json. Unduhan pertama memerlukan internet. Output membutuhkan .NET 10 Desktop Runtime x64. Tutup aplikasi sebelum build ulang.

### Pemeriksaan lokal

Tutup aplikasi lalu jalankan `app\FrameHANS.exe --check` untuk menguji pembacaan FPS dengan animasi WPF internal. Overlay akan muncul sementara dan jendela akan mengecil, kembali, lalu menutup sendiri. Hasil FPS ini hanya berlaku untuk animasi uji.

FrameHANS menyimpan hasil pemeriksaan di samping EXE. Berkas `check.txt` berisi statistik pengujian. Gambar `idle.png`, `check.png`, `viewer.png`, dan `narrow.png` memperlihatkan tampilan pada setiap tahap. Pengaturan overlay tersimpan di `settings.json`. Semua berkas ini tetap lokal.

### Batasan

Deteksi otomatis memakai ukuran dan fokus jendela. Browser dan aplikasi desktop dapat dipantau jika mengirim frame grafis. Untuk browser multi-proses, pembacaan bisa mencakup frame dari jendela lain milik browser yang sama. Jika frame tidak muncul, cek nama proses, pastikan game aktif dan periksa hak akses ETW untuk Performance Log Users. Game tertentu, fullscreen eksklusif dan proses dengan izin berbeda bisa membatasi pemantauan. Overlay memakai jendela terpisah tanpa injeksi. Kompatibilitas game perlu diuji satu per satu.

### Komponen

- [Intel PresentMon](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1) untuk event frame ETW. Pemberitahuan lisensi ada di folder tools.
- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) untuk sensor opsional, berlisensi MPL 2.0.
- Windows Performance Counters dan GlobalMemoryStatusEx untuk data sistem.

## English

**Track FPS, 1% lows, and hardware usage while gaming on Windows.** Press **F8** to hide or show the overlay while FrameHANS keeps recording frame data.

**Windows 11 x64** · C# · .NET 10 · WPF · PresentMon

### Download FrameHANS

**[Download the Windows x64 installer (.exe)](https://github.com/hansrehan12/FrameHANS/releases/download/v1.1.0/FrameHANS-Setup.exe)** · [Portable ZIP](https://github.com/hansrehan12/FrameHANS/releases/download/v1.1.0/FrameHANS-1.1.0-win-x64.zip) · [Release notes and checksums](https://github.com/hansrehan12/FrameHANS/releases/tag/v1.1.0)

1. Run **FrameHANS-Setup.exe** and follow the prompts. You can choose to add a desktop shortcut.
2. Open **FrameHANS** from the Start menu. FrameHANS requests administrator privileges to read sensors and capture frame data. Approve the Windows prompt only if you trust the file. Standard accounts need administrator credentials.
3. Start your game. Press **F8** to show or hide the overlay.

Both downloads include .NET and PresentMon. For the portable version, select **Extract All**, then run **FrameHANS.exe** from the extracted folder. Keep **PresentMon.exe** in the same folder. The portable version also requires administrator privileges.

**Code → Download ZIP** and **Source code** contain only the source files. The installer and app are unsigned. To uninstall, go to **Settings → Apps → Installed apps → FrameHANS → Uninstall**.

![FPS Viewer with a frame graph, overlay preview, and position controls](docs/fps-viewer.png)

*The screenshot shows an internal test animation. Results vary by game and hardware.*

| View | What you can do |
| --- | --- |
| Monitor PC | Compare CPU, GPU, and RAM usage alongside disk activity. |
| FPS Viewer | Review the last 60 seconds, select a process, and adjust overlay position, size, and opacity. |

[Build from source](#build-from-source) · [Run a local test](#run-a-local-test) · [Limitations](#limitations)

### What's new in v1.1.0

- **Monitor PC** shows CPU, GPU, and RAM graphs side by side. The storage table separates drive capacity from read and write activity.
- Once recording starts, **Monitor PC** shows current, average, and peak FPS along with the 1% low.
- **FPS Viewer** previews the overlay using live data. Try different positions, text sizes, and background opacity levels before opening a game.
- FrameHANS automatically tracks the active full-screen or maximized app. You can also select a process manually.
- The startup screen loads hardware data before the dashboard opens. You can test ping to an IP address or hostname and show the result in the overlay.
- FrameHANS can read CPU temperature and power through PawnIO. You can select a fan channel from the available motherboard sensors.
- The main window has a new logo, a dark title bar, and controls to minimize, maximize, restore, or close it.

### Getting started

The interface uses Indonesian labels. The steps below pair those labels with their English meanings.

1. Open FrameHANS from Start or the portable folder. If you [built it from source](#build-from-source), open `app/FrameHANS.exe`. Allow a few seconds for Windows performance counters to collect two samples.
2. Start your game and enter gameplay. You can keep full-screen mode enabled if Windows can display the overlay over that game.
3. Automatic detection starts when FrameHANS opens. To select a process manually, click **Muat ulang** (Refresh), choose the app, then click **Mulai** (Start). After pressing **Stop**, click **Mulai** with no process selected to resume automatic detection.
4. Press **F8** or click **Overlay** in the upper right. Hiding the overlay keeps recording active. It stays hidden when you switch apps. Use **FPS Viewer** to choose what to show and adjust the position, size, and background opacity.
5. Click **Stop** to stop tracking the current process. Automatic detection can resume when another full-screen app gains focus.

In automatic mode, the overlay follows the active full-screen or maximized app. It hides when you return to the desktop or dashboard until another qualifying app gains focus.

Click **−** to minimize FrameHANS to the taskbar. Click **×** to stop monitoring and close the app.

#### Full-screen games

**FPS Viewer** shows the presentation mode reported by PresentMon. While the game is active, FrameHANS checks the window order and brings the overlay to the front without taking focus. It leaves the game's display mode unchanged and does not inject code into the game.

Games can use different Windows presentation modes for full-screen output. Exclusive modes such as `Hardware: Legacy Flip` can hide the overlay even while FPS recording continues. Follow the game's rules and anti-cheat policies.

### Reading the results

- **Ping** measures ICMP latency to the IP address or hostname you enter. Click **Uji ping** (Test ping), then select **Tampilkan ping** (Show ping) in **FPS Viewer** to display the latest result. A timeout means no reply arrived in time.
- **FPS** counts present calls from one process and one active swap chain. The number of frames you see may differ. Peak and minimum FPS use complete one-second intervals. The calculation is independent of monitor refresh rate.
- **Average FPS** equals the number of frame intervals divided by their total duration in seconds. **1% low** equals 1,000 divided by the mean duration in milliseconds of the slowest 1% of intervals. FrameHANS rounds the sample count up and displays the result after 100 frames. The frame-time chart shows the last sample each second, so it can miss brief spikes.
- **Comparisons** work best if you repeat the same route at the same resolution for the same duration. Record your VSync and FPS cap settings. FrameHANS leaves game settings unchanged.
- **CPU, GPU, RAM, and disk** readings cover the whole PC. GPU usage reflects the busiest engine on the adapter with the largest dedicated memory allocation. On multi-GPU systems, the sensor may track a different adapter from the one running the game. Windows can supply CPU frequency when a clock sensor is unavailable.
- **Disk** shows used space, active time, and read and write rates. Capacity and rates use binary units. Cache data comes from the Windows Cache Bytes counter.
- **A dash (—)** means a reading is unavailable or the sensor is unsupported. On the Ryzen 5 5600 test PC, PawnIO provided temperature and power readings with administrator privileges. Sensor availability varies. We could not confirm whether Fan #2 was the CPU fan on that PC. Choose the appropriate channel in sensor settings.

### Build from source

Use Windows x64, PowerShell, and the .NET 10 SDK. From the project root, run the following commands.

~~~powershell
.\build.ps1
.\app\FrameHANS.exe
~~~

The script downloads PresentMon 2.6.1 x64 from the official release if needed, verifies its SHA-256 hash, and restores NuGet dependencies using `packages.lock.json`. The first build requires internet access. This local build requires the .NET 10 Desktop Runtime x64. Close FrameHANS before rebuilding.

### Run a local test

Close FrameHANS and run `app\FrameHANS.exe --check` from the project root. An internal WPF animation tests FPS capture. The overlay appears briefly, then the window minimizes, restores, and closes. These FPS results apply only to the test animation.

FrameHANS saves test statistics in `check.txt` beside the executable. The files `idle.png`, `check.png`, `viewer.png`, and `narrow.png` show each test stage. Overlay settings are stored in `settings.json`. These files stay on your PC.

### Limitations

Automatic detection uses window size and focus. Browsers and desktop apps can also trigger monitoring when they present frames. For multi-process browsers, readings may include frames from other windows of the same browser.

If no frames appear, check the process name, make sure the game has focus, and check ETW permissions for the Performance Log Users group. Exclusive full-screen modes, differences in process privileges, and game-specific restrictions can limit monitoring. The overlay uses a separate window. Compatibility varies by game.

### Components

- [Intel PresentMon](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1) captures ETW frame events. License notices are in the `tools` folder.
- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) provides optional sensor readings under MPL 2.0.
- Windows Performance Counters and GlobalMemoryStatusEx provide system data.

[Kembali ke atas · Back to top](#framehans)
