#pragma once
#include <string>
#include <vector>
#include <algorithm>
#include <unordered_map>
#include <windows.h>

namespace winz {

struct LangInfo {
    const wchar_t* code;
    const wchar_t* display;
};

struct LangPack {
    const wchar_t* code;
    const wchar_t* display;
    // Main UI
    const wchar_t* app_title;
    const wchar_t* btn_open;
    const wchar_t* tb_add;
    const wchar_t* tb_extract;
    const wchar_t* tb_test;
    const wchar_t* tb_delete;
    const wchar_t* tb_info;
    const wchar_t* tb_settings;
    const wchar_t* tb_about;
    const wchar_t* tb_update;
    const wchar_t* btn_up;
    const wchar_t* filter_cue;
    // Columns & types
    const wchar_t* col_name;
    const wchar_t* col_size;
    const wchar_t* col_packed;
    const wchar_t* col_ratio;
    const wchar_t* col_type;
    const wchar_t* col_modified;
    const wchar_t* parent_folder;
    const wchar_t* folder;
    const wchar_t* file;
    // Context menu
    const wchar_t* ctx_open;
    const wchar_t* ctx_extract_here;
    const wchar_t* ctx_extract_dir;
    const wchar_t* ctx_extract;
    const wchar_t* ctx_test;
    const wchar_t* ctx_add;
    const wchar_t* ctx_quick_7z;
    const wchar_t* ctx_quick_zip;
    // Common buttons & progress
    const wchar_t* btn_browse;
    const wchar_t* btn_ok;
    const wchar_t* btn_cancel;
    const wchar_t* btn_close;
    const wchar_t* btn_pause;
    const wchar_t* btn_resume;
    const wchar_t* btn_bg;
    const wchar_t* lbl_speed;
    const wchar_t* lbl_eta;
    // Setup / Uninstall / Settings / About
    const wchar_t* setup_title;
    const wchar_t* setup_btn_in;
    const wchar_t* uninst_title;
    const wchar_t* uninst_btn;
    const wchar_t* set_title;
    const wchar_t* set_apply;
    const wchar_t* about_title;
    const wchar_t* about_btn_check;
    const wchar_t* about_btn_download;
};

inline const std::vector<LangPack>& GetAllLangPacks() {
    static const std::vector<LangPack> packs = {
        // 1. English (Default)
        { L"en", L"English (Default)",
          L"WinZ — Archive Manager", L"Open", L"Add", L"Extract", L"Test", L"Delete", L"Info", L"Settings", L"About", L"Update", L"↑ Up", L"Filter files...",
          L"Name", L"Size", L"Packed", L"Ratio", L"Type", L"Modified", L"Parent folder", L"Folder", L"File",
          L"Open with WinZ", L"Extract Here", L"Extract to folder\\", L"Extract files...", L"Test archive", L"Add to archive...", L"Quick compress to .7z", L"Quick compress to .zip",
          L"Browse...", L"OK", L"Cancel", L"Close", L"Pause", L"Resume", L"Background", L"Speed:", L"ETA:",
          L"WinZ v5.1.0 Setup", L"Install", L"Uninstall WinZ v5.1.0", L"Uninstall", L"WinZ Settings", L"Apply && Reset Icons", L"About WinZ & Software Update", L"Check Now", L"Download && Install" },

        // 2. Vietnamese (Vietnam)
        { L"vi", L"Tiếng Việt — Vietnamese (Vietnam)",
          L"WinZ — Trình quản lý tệp nén", L"Mở tệp", L"Nén", L"Giải nén", L"Kiểm tra", L"Xóa", L"Thông tin", L"Cài đặt", L"Giới thiệu", L"Cập nhật", L"↑ Lên", L"Lọc nhanh tệp...",
          L"Tên", L"Kích thước", L"Đã nén", L"Tỷ lệ", L"Loại", L"Ngày sửa đổi", L"Thư mục cha", L"Thư mục", L"Tệp tin",
          L"Mở bằng WinZ", L"Giải nén tại đây", L"Giải nén vào thư mục riêng", L"Giải nén đến thư mục...", L"Kiểm tra", L"Thêm vào tệp nén...", L"Nén nhanh thành .7z", L"Nén nhanh thành .zip",
          L"Duyệt...", L"Đồng ý", L"Hủy bỏ", L"Đóng", L"Tạm dừng", L"Tiếp tục", L"Chạy nền", L"Tốc độ:", L"Còn lại:",
          L"Cài đặt WinZ v5.1.0", L"Cài đặt ngay", L"Gỡ cài đặt WinZ v5.1.0", L"Gỡ cài đặt", L"Cài đặt WinZ", L"Áp dụng && Đặt lại biểu tượng", L"Giới thiệu WinZ & Cập nhật phần mềm", L"Kiểm tra", L"Tải && Cài đặt" },

        // 3. Chinese Simplified (China / Singapore)
        { L"zh-CN", L"中文 (简体) — Chinese Simplified (China)",
          L"WinZ — 压缩文件管理器", L"打开", L"添加", L"解压", L"测试", L"删除", L"信息", L"设置", L"关于", L"更新", L"↑ 上级", L"筛选文件...",
          L"名称", L"大小", L"压缩后", L"压缩率", L"类型", L"修改日期", L"上级文件夹", L"文件夹", L"文件",
          L"用 WinZ 打开", L"解压到当前文件夹", L"解压到单独文件夹\\", L"解压文件...", L"测试压缩包", L"添加到压缩包...", L"快速压缩为 .7z", L"快速压缩为 .zip",
          L"浏览...", L"确定", L"取消", L"关闭", L"暂停", L"继续", L"后台运行", L"速度:", L"剩余:",
          L"安装 WinZ v5.1.0", L"立即安装", L"卸载 WinZ v5.1.0", L"卸载", L"WinZ 设置", L"应用 && 重置图标", L"关于 WinZ & 软件更新", L"检查更新", L"下载 && 安装" },

        // 4. Chinese Traditional (Taiwan / Hong Kong)
        { L"zh-TW", L"中文 (繁體) — Chinese Traditional (Taiwan)",
          L"WinZ — 壓縮檔管理員", L"開啟", L"壓縮", L"解壓縮", L"測試", L"刪除", L"資訊", L"設定", L"關於", L"更新", L"↑ 上層", L"篩選檔案...",
          L"名稱", L"大小", L"壓縮後", L"壓縮率", L"類型", L"修改日期", L"上層資料夾", L"資料夾", L"檔案",
          L"以 WinZ 開啟", L"解壓縮至此", L"解壓縮至資料夾\\", L"解壓縮檔案...", L"測試壓縮檔", L"加入壓縮檔...", L"快速壓縮為 .7z", L"快速壓縮為 .zip",
          L"瀏覽...", L"確定", L"取消", L"關閉", L"暫停", L"繼續", L"背景執行", L"速度:", L"剩餘:",
          L"安裝 WinZ v5.1.0", L"立即安裝", L"解除安裝 WinZ v5.1.0", L"解除安裝", L"WinZ 設定", L"套用 && 重設圖示", L"關於 WinZ & 軟體更新", L"檢查更新", L"下載 && 安裝" },

        // 5. Japanese (Japan)
        { L"ja", L"日本語 — Japanese (Japan)",
          L"WinZ — 書庫マネージャー", L"開く", L"圧縮", L"解凍", L"テスト", L"削除", L"情報", L"設定", L"バージョン", L"更新", L"↑ 上へ", L"フィルター...",
          L"名前", L"サイズ", L"圧縮後", L"圧縮率", L"種類", L"更新日時", L"親フォルダー", L"フォルダー", L"ファイル",
          L"WinZ で開く", L"ここに解凍", L"フォルダーに解凍\\", L"指定場所へ解凍...", L"アーカイブをテスト", L"アーカイブに追加...", L".7z にクイック圧縮", L".zip にクイック圧縮",
          L"参照...", L"OK", L"キャンセル", L"閉じる", L"一時停止", L"再開", L"バックグラウンド", L"速度:", L"残り:",
          L"WinZ v5.1.0 セットアップ", L"インストール", L"WinZ v5.1.0 アンインストール", L"アンインストール", L"WinZ 設定", L"適用 && アイコン再設定", L"WinZ について & 更新", L"更新を確認", L"ダウンロード && インストール" },

        // 6. Korean (South Korea)
        { L"ko", L"한국어 — Korean (South Korea)",
          L"WinZ — 압축 관리자", L"열기", L"압축", L"풀기", L"검사", L"삭제", L"정보", L"설정", L"정보", L"업데이트", L"↑ 위로", L"파일 필터...",
          L"이름", L"크기", L"압축 크기", L"압축률", L"유형", L"수정 날짜", L"상위 폴더", L"폴더", L"파일",
          L"WinZ로 열기", L"여기에 풀기", L"폴더에 풀기\\", L"압축 풀기...", L"압축 검사", L"압축 파일에 추가...", L".7z로 빠른 압축", L".zip으로 빠른 압축",
          L"찾아보기...", L"확인", L"취소", L"닫기", L"일시정지", L"재개", L"백그라운드", L"속도:", L"남은 시간:",
          L"WinZ v5.1.0 설치", L"설치", L"WinZ v5.1.0 제거", L"제거", L"WinZ 설정", L"적용 && 아이콘 재설정", L"WinZ 정보 & 업데이트", L"업데이트 확인", L"다운로드 && 설치" },

        // 7. Thai (Thailand)
        { L"th", L"ภาษาไทย — Thai (Thailand)",
          L"WinZ — โปรแกรมบีบอัดไฟล์", L"เปิด", L"บีบอัด", L"แตกไฟล์", L"ทดสอบ", L"ลบ", L"ข้อมูล", L"ตั้งค่า", L"เกี่ยวกับ", L"อัปเดต", L"↑ ขึ้น", L"กรองไฟล์...",
          L"ชื่อ", L"ขนาด", L"หลังบีบอัด", L"อัตราส่วน", L"ชนิด", L"แก้ไขล่าสุด", L"โฟลเดอร์แม่", L"โฟลเดอร์", L"ไฟล์",
          L"เปิดด้วย WinZ", L"แตกไฟล์ที่นี่", L"แตกไฟล์ไปยังโฟลเดอร์\\", L"แตกไฟล์...", L"ทดสอบไฟล์บีบอัด", L"เพิ่มลงไฟล์บีบอัด...", L"บีบอัดด่วนเป็น .7z", L"บีบอัดด่วนเป็น .zip",
          L"เรียกดู...", L"ตกลง", L"ยกเลิก", L"ปิด", L"หยุดชั่วคราว", L"ทำต่อ", L"พื้นหลัง", L"ความเร็ว:", L"เหลืออีก:",
          L"ติดตั้ง WinZ v5.1.0", L"ติดตั้งทันที", L"ถอนการติดตั้ง WinZ v5.1.0", L"ถอนการติดตั้ง", L"ตั้งค่า WinZ", L"ใช้ && รีเซ็ตไอคอน", L"เกี่ยวกับ WinZ & อัปเดต", L"ตรวจสอบ", L"ดาวน์โหลด && ติดตั้ง" },

        // 8. Hindi (India)
        { L"hi", L"हिन्दी — Hindi (India)",
          L"WinZ — आर्काइव मैनेजर", L"खोलें", L"संपीड़ित", L"निकालें", L"जांचें", L"हटाएं", L"जानकारी", L"सेटिंग्स", L"परिचय", L"अपडेट", L"↑ ऊपर", L"फ़ाइल फ़िल्टर...",
          L"नाम", L"आकार", L"संकुचित", L"अनुपात", L"प्रकार", L"संशोधित", L"पैरेंट फ़ोल्डर", L"फ़ोल्डर", L"फ़ाइल",
          L"WinZ से खोलें", L"यहाँ निकालें", L"फ़ोल्डर में निकालें\\", L"फ़ाइलें निकालें...", L"आर्काइव जांचें", L"आर्काइव में जोड़ें...", L".7z में संपीड़ित करें", L".zip में संपीड़ित करें",
          L"ब्राउज़...", L"ठीक है", L"रद्द करें", L"बंद करें", L"रोकें", L"जारी रखें", L"पृष्ठभूमि", L"गति:", L"शेष:",
          L"WinZ v5.1.0 इंस्टॉलर", L"इंस्टॉल करें", L"WinZ v5.1.0 अनइंस्टॉल", L"अनइंस्टॉल करें", L"WinZ सेटिंग्स", L"लागू करें && आइकन रीसेट", L"WinZ परिचय & अपडेट", L"जांचें", L"डाउनलोड && इंस्टॉल" },

        // 9. French (France / Belgium / Switzerland / Canada)
        { L"fr", L"Français — French (France)",
          L"WinZ — Gestionnaire d'archives", L"Ouvrir", L"Ajouter", L"Extraire", L"Tester", L"Supprimer", L"Infos", L"Paramètres", L"À propos", L"Mise à jour", L"↑ Haut", L"Filtrer...",
          L"Nom", L"Taille", L"Compressé", L"Ratio", L"Type", L"Modifié", L"Dossier parent", L"Dossier", L"Fichier",
          L"Ouvrir avec WinZ", L"Extraire ici", L"Extraire vers dossier\\", L"Extraire les fichiers...", L"Tester l'archive", L"Ajouter à l'archive...", L"Compresser en .7z", L"Compresser en .zip",
          L"Parcourir...", L"OK", L"Annuler", L"Fermer", L"Pause", L"Reprendre", L"Arrière-plan", L"Vitesse :", L"Restant :",
          L"Installation de WinZ v5.1.0", L"Installer", L"Désinstaller WinZ v5.1.0", L"Désinstaller", L"Paramètres WinZ", L"Appliquer && Icônes", L"À propos de WinZ & Mise à jour", L"Vérifier", L"Télécharger && Installer" },

        // 10. German (Germany / Austria / Switzerland)
        { L"de", L"Deutsch — German (Germany)",
          L"WinZ — Archivmanager", L"Öffnen", L"Hinzufügen", L"Entpacken", L"Testen", L"Löschen", L"Info", L"Einstellungen", L"Über", L"Update", L"↑ Hoch", L"Filtern...",
          L"Name", L"Größe", L"Gepackt", L"Rate", L"Typ", L"Geändert", L"Übergeordneter Ordner", L"Ordner", L"Datei",
          L"Mit WinZ öffnen", L"Hier entpacken", L"In Ordner entpacken\\", L"Dateien entpacken...", L"Archiv testen", L"Zum Archiv hinzufügen...", L"Schnell als .7z packen", L"Schnell als .zip packen",
          L"Durchsuchen...", L"OK", L"Abbrechen", L"Schließen", L"Pause", L"Fortsetzen", L"Hintergrund", L"Tempo:", L"Restzeit:",
          L"WinZ v5.1.0 Setup", L"Installieren", L"WinZ v5.1.0 deinstallieren", L"Deinstallieren", L"WinZ Einstellungen", L"Anwenden && Symbole", L"Über WinZ & Update", L"Prüfen", L"Herunterladen && Installieren" },

        // 11. Spanish (Spain / Latin America)
        { L"es", L"Español — Spanish (Spain)",
          L"WinZ — Gestor de archivos", L"Abrir", L"Añadir", L"Extraer", L"Probar", L"Eliminar", L"Info", L"Ajustes", L"Acerca de", L"Actualizar", L"↑ Subir", L"Filtrar...",
          L"Nombre", L"Tamaño", L"Comprimido", L"Ratio", L"Tipo", L"Modificado", L"Carpeta superior", L"Carpeta", L"Archivo",
          L"Abrir con WinZ", L"Extraer aquí", L"Extraer en carpeta\\", L"Extraer archivos...", L"Probar archivo", L"Añadir al archivo...", L"Comprimir en .7z", L"Comprimir en .zip",
          L"Examinar...", L"Aceptar", L"Cancelar", L"Cerrar", L"Pausar", L"Reanudar", L"Segundo plano", L"Velocidad:", L"Restante:",
          L"Instalar WinZ v5.1.0", L"Instalar", L"Desinstalar WinZ v5.1.0", L"Desinstalar", L"Ajustes de WinZ", L"Aplicar && Iconos", L"Acerca de WinZ & Actualización", L"Comprobar", L"Descargar && Instalar" },

        // 12. Portuguese (Portugal / Brazil)
        { L"pt", L"Português — Portuguese (Portugal / Brazil)",
          L"WinZ — Gerenciador de arquivos", L"Abrir", L"Adicionar", L"Extrair", L"Testar", L"Excluir", L"Info", L"Configurações", L"Sobre", L"Atualizar", L"↑ Acima", L"Filtrar...",
          L"Nome", L"Tamanho", L"Compactado", L"Taxa", L"Tipo", L"Modificado", L"Pasta superior", L"Pasta", L"Arquivo",
          L"Abrir com WinZ", L"Extrair aqui", L"Extrair para pasta\\", L"Extrair arquivos...", L"Testar arquivo", L"Adicionar ao arquivo...", L"Compactar para .7z", L"Compactar para .zip",
          L"Procurar...", L"OK", L"Cancelar", L"Fechar", L"Pausar", L"Retomar", L"Segundo plano", L"Velocidade:", L"Restante:",
          L"Instalar WinZ v5.1.0", L"Instalar", L"Desinstalar WinZ v5.1.0", L"Desinstalar", L"Configurações WinZ", L"Aplicar && Ícones", L"Sobre WinZ & Atualização", L"Verificar", L"Baixar && Instalar" },

        // 13. Russian (Russia)
        { L"ru", L"Русский — Russian (Russia)",
          L"WinZ — Архиватор", L"Открыть", L"Добавить", L"Извлечь", L"Тест", L"Удалить", L"Инфо", L"Настройки", L"О программе", L"Обновить", L"↑ Вверх", L"Фильтр...",
          L"Имя", L"Размер", L"Сжатый", L"Степень", L"Тип", L"Изменён", L"Родительская папка", L"Папка", L"Файл",
          L"Открыть в WinZ", L"Извлечь сюда", L"Извлечь в папку\\", L"Извлечь файлы...", L"Проверить архив", L"Добавить в архив...", L"Сжать в .7z", L"Сжать в .zip",
          L"Обзор...", L"ОК", L"Отмена", L"Закрыть", L"Пауза", L"Продолжить", L"В фоне", L"Скорость:", L"Осталось:",
          L"Установка WinZ v5.1.0", L"Установить", L"Удаление WinZ v5.1.0", L"Удалить", L"Настройки WinZ", L"Применить && Значки", L"О WinZ & Обновление", L"Проверить", L"Скачать && Установить" },

        // 14. Italian (Italy)
        { L"it", L"Italiano — Italian (Italy)",
          L"WinZ — Gestore archivi", L"Apri", L"Aggiungi", L"Estrai", L"Verifica", L"Elimina", L"Info", L"Impostazioni", L"Info app", L"Aggiorna", L"↑ Su", L"Filtra...",
          L"Nome", L"Dimensione", L"Compresso", L"Rapporto", L"Tipo", L"Modificato", L"Cartella superiore", L"Cartella", L"File",
          L"Apri con WinZ", L"Estrai qui", L"Estrai in cartella\\", L"Estrai file...", L"Verifica archivio", L"Aggiungi all'archivio...", L"Comprimi in .7z", L"Comprimi in .zip",
          L"Sfoglia...", L"OK", L"Annulla", L"Chiudi", L"Pausa", L"Riprendi", L"Sfondo", L"Velocità:", L"Rimanente:",
          L"Installazione WinZ v5.1.0", L"Installa", L"Disinstalla WinZ v5.1.0", L"Disinstalla", L"Impostazioni WinZ", L"Applica && Icone", L"Info su WinZ & Aggiornamenti", L"Controlla", L"Scarica && Installa" },

        // 15. Indonesian (Indonesia)
        { L"id", L"Bahasa Indonesia — Indonesian (Indonesia)",
          L"WinZ — Pengelola Arsip", L"Buka", L"Tambah", L"Ekstrak", L"Uji", L"Hapus", L"Info", L"Pengaturan", L"Tentang", L"Perbarui", L"↑ Atas", L"Saring berkas...",
          L"Nama", L"Ukuran", L"Terkompresi", L"Rasio", L"Tipe", L"Diubah", L"Folder induk", L"Folder", L"Berkas",
          L"Buka dengan WinZ", L"Ekstrak di sini", L"Ekstrak ke folder\\", L"Ekstrak berkas...", L"Uji arsip", L"Tambahkan ke arsip...", L"Kompres cepat ke .7z", L"Kompres cepat ke .zip",
          L"Telusuri...", L"OK", L"Batal", L"Tutup", L"Jeda", L"Lanjutkan", L"Latar belakang", L"Kecepatan:", L"Sisa:",
          L"Pemasangan WinZ v5.1.0", L"Pasang", L"Hapus WinZ v5.1.0", L"Hapus", L"Pengaturan WinZ", L"Terapkan && Ikon", L"Tentang WinZ & Pembaruan", L"Periksa", L"Unduh && Pasang" },

        // 16. Arabic (Saudi Arabia / Egypt / UAE / Arab World)
        { L"ar", L"العربية — Arabic",
          L"WinZ — مدير الأرشيف", L"فتح", L"ضغط", L"استخراج", L"اختبار", L"حذف", L"معلومات", L"الإعدادات", L"حول", L"تحديث", L"↑ أعلى", L"تصفية...",
          L"الاسم", L"الحجم", L"المضغوط", L"النسبة", L"النوع", L"تاريخ التعديل", L"المجلد الأصلي", L"مجلد", L"ملف",
          L"فتح باستخدام WinZ", L"استخراج هنا", L"استخراج إلى مجلد\\", L"استخراج الملفات...", L"اختبار الأرشيف", L"إضافة إلى الأرشيف...", L"ضغط سريع إلى .7z", L"ضغط سريع إلى .zip",
          L"استعراض...", L"موافق", L"إلغاء", L"إغلاق", L"إيقاف مؤقت", L"استئناف", L"في الخلفية", L"السرعة:", L"المتبقي:",
          L"تثبيت WinZ v5.1.0", L"تثبيت", L"إزالة WinZ v5.1.0", L"إزالة", L"إعدادات WinZ", L"تطبيق && الأيقونات", L"حول WinZ & التحديث", L"تحقق", L"تنزيل && تثبيت" },

        // 17. Turkish (Turkey)
        { L"tr", L"Türkçe — Turkish (Turkey)",
          L"WinZ — Arşiv Yöneticisi", L"Aç", L"Ekle", L"Çıkar", L"Sına", L"Sil", L"Bilgi", L"Ayarlar", L"Hakkında", L"Güncelle", L"↑ Yukarı", L"Filtrele...",
          L"Ad", L"Boyut", L"Sıkıştırılmış", L"Oran", L"Tür", L"Değiştirilme", L"Üst klasör", L"Klasör", L"Dosya",
          L"WinZ ile aç", L"Buraya çıkar", L"Klasöre çıkar\\", L"Dosyaları çıkar...", L"Arşivi sına", L"Arşive ekle...", L".7z olarak sıkıştır", L".zip olarak sıkıştır",
          L"Gözat...", L"Tamam", L"İptal", L"Kapat", L"Duraklat", L"Devam et", L"Arka plan", L"Hız:", L"Kalan:",
          L"WinZ v5.1.0 Kurulumu", L"Kur", L"WinZ v5.1.0 Kaldır", L"Kaldır", L"WinZ Ayarları", L"Uygula && Simgeler", L"WinZ Hakkında & Güncelleme", L"Denetle", L"İndir && Kur" },

        // 18. Polish (Poland)
        { L"pl", L"Polski — Polish (Poland)",
          L"WinZ — Menedżer archiwów", L"Otwórz", L"Dodaj", L"Wypakuj", L"Testuj", L"Usuń", L"Info", L"Ustawienia", L"O programie", L"Aktualizuj", L"↑ W górę", L"Filtruj...",
          L"Nazwa", L"Rozmiar", L"Spakowany", L"Stopień", L"Typ", L"Zmodyfikowano", L"Folder nadrzędny", L"Folder", L"Plik",
          L"Otwórz w WinZ", L"Wypakuj tutaj", L"Wypakuj do folderu\\", L"Wypakuj pliki...", L"Testuj archiwum", L"Dodaj do archiwum...", L"Szybko spakuj do .7z", L"Szybko spakuj do .zip",
          L"Przeglądaj...", L"OK", L"Anuluj", L"Zamknij", L"Pauza", L"Wznów", L"W tle", L"Prędkość:", L"Pozostało:",
          L"Instalator WinZ v5.1.0", L"Zainstaluj", L"Odinstaluj WinZ v5.1.0", L"Odinstaluj", L"Ustawienia WinZ", L"Zastosuj && Ikony", L"O WinZ & Aktualizacja", L"Sprawdź", L"Pobierz && Zainstaluj" },

        // 19. Dutch (Netherlands / Belgium)
        { L"nl", L"Nederlands — Dutch (Netherlands)",
          L"WinZ — Archiefbeheer", L"Openen", L"Toevoegen", L"Uitpakken", L"Testen", L"Verwijderen", L"Info", L"Instellingen", L"Over", L"Updaten", L"↑ Omhoog", L"Filteren...",
          L"Naam", L"Grootte", L"Ingepakt", L"Ratio", L"Type", L"Gewijzigd", L"Bovenliggende map", L"Map", L"Bestand",
          L"Openen met WinZ", L"Hier uitpakken", L"Uitpakken naar map\\", L"Bestanden uitpakken...", L"Archief testen", L"Toevoegen aan archief...", L"Snel inpakken naar .7z", L"Snel inpakken naar .zip",
          L"Bladeren...", L"OK", L"Annuleren", L"Sluiten", L"Pauzeren", L"Hervatten", L"Achtergrond", L"Snelheid:", L"Resterend:",
          L"WinZ v5.1.0 Installatie", L"Installeren", L"WinZ v5.1.0 Verwijderen", L"Verwijderen", L"WinZ Instellingen", L"Toepassen && Pictogrammen", L"Over WinZ & Update", L"Controleren", L"Downloaden && Installeren" },

        // 20. Ukrainian (Ukraine)
        { L"uk", L"Українська — Ukrainian (Ukraine)",
          L"WinZ — Архіватор", L"Відкрити", L"Додати", L"Розпакувати", L"Перевірити", L"Видалити", L"Інфо", L"Налаштування", L"Про програму", L"Оновити", L"↑ Вгору", L"Фільтр...",
          L"Ім'я", L"Розмір", L"Стиснутий", L"Ступінь", L"Тип", L"Змінено", L"Батьківська тека", L"Тека", L"Файл",
          L"Відкрити у WinZ", L"Розпакувати сюди", L"Розпакувати в теку\\", L"Розпакувати файли...", L"Перевірити архів", L"Додати до архіву...", L"Стиснути в .7z", L"Стиснути в .zip",
          L"Огляд...", L"ОК", L"Скасувати", L"Закрити", L"Пауза", L"Продовжити", L"У фоні", L"Швидкість:", L"Залишилось:",
          L"Встановлення WinZ v5.1.0", L"Встановити", L"Видалення WinZ v5.1.0", L"Видалити", L"Налаштування WinZ", L"Застосувати && Значки", L"Про WinZ & Оновлення", L"Перевірити", L"Завантажити && Встановити" },

        // 21. Czech (Czech Republic)
        { L"cs", L"Čeština — Czech (Czechia)",
          L"WinZ — Správce archivů", L"Otevřít", L"Přidat", L"Rozbalit", L"Otestovat", L"Smazat", L"Info", L"Nastavení", L"O aplikaci", L"Aktualizace", L"↑ Nahoru", L"Filtrovat...",
          L"Název", L"Velikost", L"Komprimováno", L"Poměr", L"Typ", L"Změněno", L"Nadřazená složka", L"Složka", L"Soubor",
          L"Otevřít v WinZ", L"Rozbalit sem", L"Rozbalit do složky\\", L"Rozbalit soubory...", L"Otestovat archiv", L"Přidat do archivu...", L"Zabalit do .7z", L"Zabalit do .zip",
          L"Procházet...", L"OK", L"Zrušit", L"Zavřít", L"Pozastavit", L"Pokračovat", L"Na pozadí", L"Rychlost:", L"Zbývá:",
          L"Instalace WinZ v5.1.0", L"Instalovat", L"Odinstalovat WinZ v5.1.0", L"Odinstalovat", L"Nastavení WinZ", L"Použít && Ikony", L"O WinZ & Aktualizace", L"Zkontrolovat", L"Stáhnout && Instalovat" },

        // 22. Slovak (Slovakia)
        { L"sk", L"Slovenčina — Slovak (Slovakia)",
          L"WinZ — Správca archívov", L"Otvoriť", L"Pridať", L"Rozbaliť", L"Testovať", L"Vymazať", L"Info", L"Nastavenia", L"O aplikácii", L"Aktualizácia", L"↑ Hore", L"Filtrovať...",
          L"Názov", L"Veľkosť", L"Komprimované", L"Pomer", L"Typ", L"Zmenené", L"Nadradený priečinok", L"Priečinok", L"Súbor",
          L"Otvoriť vo WinZ", L"Rozbaliť sem", L"Rozbaliť do priečinka\\", L"Rozbaliť súbory...", L"Otestovať archív", L"Pridať do archívu...", L"Zabaliť do .7z", L"Zabaliť do .zip",
          L"Prehľadávať...", L"OK", L"Zrušiť", L"Zavrieť", L"Pozastaviť", L"Pokračovať", L"Na pozadí", L"Rýchlosť:", L"Zostáva:",
          L"Inštalácia WinZ v5.1.0", L"Inštalovať", L"Odinštalovať WinZ v5.1.0", L"Odinštalovať", L"Nastavenia WinZ", L"Použiť && Ikony", L"O WinZ & Aktualizácia", L"Skontrolovať", L"Stiahnuť && Inštalovať" },

        // 23. Hungarian (Hungary)
        { L"hu", L"Magyar — Hungarian (Hungary)",
          L"WinZ — Archívumkezelő", L"Megnyitás", L"Hozzáadás", L"Kibontás", L"Teszt", L"Törlés", L"Infó", L"Beállítások", L"Névjegy", L"Frissítés", L"↑ Fel", L"Szűrés...",
          L"Név", L"Méret", L"Tömörített", L"Arány", L"Típus", L"Módosítva", L"Szülőmappa", L"Mappa", L"Fájl",
          L"Megnyitás WinZ-vel", L"Kibontás ide", L"Kibontás mappába\\", L"Fájlok kibontása...", L"Archívum tesztelése", L"Hozzáadás archívumhoz...", L"Tömörítés .7z-be", L"Tömörítés .zip-be",
          L"Tallózás...", L"OK", L"Mégse", L"Bezárás", L"Szünet", L"Folytatás", L"Háttérben", L"Sebesség:", L"Hátralévő:",
          L"WinZ v5.1.0 Telepítő", L"Telepítés", L"WinZ v5.1.0 Eltávolítás", L"Eltávolítás", L"WinZ Beállítások", L"Alkalmaz && Ikonok", L"WinZ Névjegy & Frissítés", L"Ellenőrzés", L"Letöltés && Telepítés" },

        // 24. Romanian (Romania / Moldova)
        { L"ro", L"Română — Romanian (Romania)",
          L"WinZ — Manager arhive", L"Deschide", L"Adaugă", L"Extrage", L"Testează", L"Șterge", L"Info", L"Setări", L"Despre", L"Actualizare", L"↑ Sus", L"Filtrare...",
          L"Nume", L"Dimensiune", L"Comprimat", L"Raport", L"Tip", L"Modificat", L"Dosar părinte", L"Dosar", L"Fișier",
          L"Deschide cu WinZ", L"Extrage aici", L"Extrage în dosar\\", L"Extrage fișiere...", L"Testează arhiva", L"Adaugă în arhivă...", L"Comprimă în .7z", L"Comprimă în .zip",
          L"Răsfoiește...", L"OK", L"Anulare", L"Închide", L"Pauză", L"Reluare", L"Fundal", L"Viteză:", L"Rămas:",
          L"Instalare WinZ v5.1.0", L"Instalează", L"Dezinstalare WinZ v5.1.0", L"Dezinstalează", L"Setări WinZ", L"Aplică && Pictograme", L"Despre WinZ & Actualizare", L"Verifică", L"Descarcă && Instalează" },

        // 25. Bulgarian (Bulgaria)
        { L"bg", L"Български — Bulgarian (Bulgaria)",
          L"WinZ — Архиватор", L"Отвори", L"Добави", L"Извлечи", L"Тест", L"Изтрий", L"Инфо", L"Настройки", L"Относно", L"Обнови", L"↑ Нагоре", L"Филтър...",
          L"Име", L"Размер", L"Компресиран", L"Съотношение", L"Тип", L"Променен", L"Горна папка", L"Папка", L"Файл",
          L"Отвори с WinZ", L"Извлечи тук", L"Извлечи в папка\\", L"Извлечи файлове...", L"Тествай архив", L"Добави в архив...", L"Компресирай в .7z", L"Компресирай в .zip",
          L"Преглед...", L"ОК", L"Отказ", L"Затвори", L"Пауза", L"Продължи", L"На заден план", L"Скорост:", L"Остава:",
          L"Инсталиране на WinZ v5.1.0", L"Инсталирай", L"Деинсталиране на WinZ v5.1.0", L"Деинсталирай", L"Настройки WinZ", L"Приложи && Икони", L"Относно WinZ & Обновяване", L"Провери", L"Изтегли && Инсталирай" },

        // 26. Greek (Greece / Cyprus)
        { L"el", L"Ελληνικά — Greek (Greece)",
          L"WinZ — Διαχειριστής αρχείων", L"Άνοιγμα", L"Προσθήκη", L"Εξαγωγή", L"Έλεγχος", L"Διαγραφή", L"Πληροφορίες", L"Ρυθμίσεις", L"Σχετικά", L"Ενημέρωση", L"↑ Πάνω", L"Φίλτρο...",
          L"Όνομα", L"Μέγεθος", L"Συμπιεσμένο", L"Λόγος", L"Τύπος", L"Τροποποιήθηκε", L"Γονικός φάκελος", L"Φάκελος", L"Αρχείο",
          L"Άνοιγμα με WinZ", L"Εξαγωγή εδώ", L"Εξαγωγή σε φάκελο\\", L"Εξαγωγή αρχείων...", L"Έλεγχος αρχείου", L"Προσθήκη σε αρχείο...", L"Συμπίεση σε .7z", L"Συμπίεση σε .zip",
          L"Αναζήτηση...", L"OK", L"Ακύρωση", L"Κλείσιμο", L"Παύση", L"Συνέχεια", L"Παρασκήνιο", L"Ταχύτητα:", L"Υπόλοιπο:",
          L"Εγκατάσταση WinZ v5.1.0", L"Εγκατάσταση", L"Απεγκατάσταση WinZ v5.1.0", L"Απεγκατάσταση", L"Ρυθμίσεις WinZ", L"Εφαρμογή && Εικονίδια", L"Σχετικά με WinZ & Ενημέρωση", L"Έλεγχος", L"Λήψη && Εγκατάσταση" },

        // 27. Swedish (Sweden)
        { L"sv", L"Svenska — Swedish (Sweden)",
          L"WinZ — Arkivhanterare", L"Öppna", L"Lägg till", L"Extrahera", L"Testa", L"Ta bort", L"Info", L"Inställningar", L"Om", L"Uppdatera", L"↑ Upp", L"Filtrera...",
          L"Namn", L"Storlek", L"Packad", L"Kvot", L"Typ", L"Ändrad", L"Överordnad mapp", L"Mapp", L"Fil",
          L"Öppna med WinZ", L"Extrahera här", L"Extrahera till mapp\\", L"Extrahera filer...", L"Testa arkiv", L"Lägg till i arkiv...", L"Packa till .7z", L"Packa till .zip",
          L"Bläddra...", L"OK", L"Avbryt", L"Stäng", L"Pausa", L"Fortsätt", L"Bakgrund", L"Hastighet:", L"Återstår:",
          L"Installera WinZ v5.1.0", L"Installera", L"Avinstallera WinZ v5.1.0", L"Avinstallera", L"WinZ Inställningar", L"Tillämpa && Ikoner", L"Om WinZ & Uppdatering", L"Sök nu", L"Ladda ner && Installera" },

        // 28. Norwegian (Norway)
        { L"nb", L"Norsk — Norwegian (Norway)",
          L"WinZ — Arkivbehandler", L"Åpne", L"Legg til", L"Pakk ut", L"Test", L"Slett", L"Info", L"Innstillinger", L"Om", L"Oppdater", L"↑ Opp", L"Filtrer...",
          L"Navn", L"Størrelse", L"Pakket", L"Forhold", L"Type", L"Endret", L"Overordnet mappe", L"Mappe", L"Fil",
          L"Åpne med WinZ", L"Pakk ut her", L"Pakk ut til mappe\\", L"Pakk ut filer...", L"Test arkiv", L"Legg til i arkiv...", L"Pakk til .7z", L"Pakk til .zip",
          L"Bla gjennom...", L"OK", L"Avbryt", L"Lukk", L"Pause", L"Fortsett", L"Bakgrunn", L"Hastighet:", L"Gjenstår:",
          L"Installer WinZ v5.1.0", L"Installer", L"Avinstaller WinZ v5.1.0", L"Avinstaller", L"WinZ Innstillinger", L"Bruk && Ikoner", L"Om WinZ & Oppdatering", L"Sjekk nå", L"Last ned && Installer" },

        // 29. Danish (Denmark)
        { L"da", L"Dansk — Danish (Denmark)",
          L"WinZ — Arkivhåndtering", L"Åbn", L"Tilføj", L"Udpak", L"Test", L"Slet", L"Info", L"Indstillinger", L"Om", L"Opdater", L"↑ Op", L"Filtrer...",
          L"Navn", L"Størrelse", L"Pakket", L"Forhold", L"Type", L"Ændret", L"Overordnet mappe", L"Mappe", L"Fil",
          L"Åbn med WinZ", L"Udpak her", L"Udpak til mappe\\", L"Udpak filer...", L"Test arkiv", L"Tilføj til arkiv...", L"Pak til .7z", L"Pak til .zip",
          L"Gennemse...", L"OK", L"Annuller", L"Luk", L"Pause", L"Genoptag", L"Baggrund", L"Hastighed:", L"Tilbage:",
          L"Installer WinZ v5.1.0", L"Installer", L"Afinstaller WinZ v5.1.0", L"Afinstaller", L"WinZ Indstillinger", L"Anvend && Ikoner", L"Om WinZ & Opdatering", L"Tjek nu", L"Download && Installer" },

        // 30. Finnish (Finland)
        { L"fi", L"Suomi — Finnish (Finland)",
          L"WinZ — Arkistonhallinta", L"Avaa", L"Lisää", L"Pura", L"Testaa", L"Poista", L"Tiedot", L"Asetukset", L"Tietoja", L"Päivitä", L"↑ Ylös", L"Suodata...",
          L"Nimi", L"Koko", L"Pakattu", L"Suhde", L"Tyyppi", L"Muokattu", L"Yläkansio", L"Kansio", L"Tiedosto",
          L"Avaa WinZ:llä", L"Pura tähän", L"Pura kansioon\\", L"Pura tiedostot...", L"Testaa arkisto", L"Lisää arkistoon...", L"Pakkaa .7z-tiedostoksi", L"Pakkaa .zip-tiedostoksi",
          L"Selaa...", L"OK", L"Peruuta", L"Sulje", L"Keskeytä", L"Jatka", L"Taustalle", L"Nopeus:", L"Jäljellä:",
          L"WinZ v5.1.0 Asennus", L"Asenna", L"Poista WinZ v5.1.0", L"Poista asennus", L"WinZ Asetukset", L"Käytä && Kuvakkeet", L"Tietoja WinZ:stä & Päivitys", L"Tarkista", L"Lataa && Asenna" },

        // 31. Icelandic (Iceland)
        { L"is", L"Íslenska — Icelandic (Iceland)",
          L"WinZ — Skjalasafnsstjóri", L"Opna", L"Bæta við", L"Afþjappa", L"Prófa", L"Eyða", L"Upplýsingar", L"Stillingar", L"Um", L"Uppfæra", L"↑ Upp", L"Sía...",
          L"Nafn", L"Stærð", L"Þjappað", L"Hlutfall", L"Tegund", L"Breytt", L"Yfirmappa", L"Mappa", L"Skrá",
          L"Opna með WinZ", L"Afþjappa hér", L"Afþjappa í möppu\\", L"Afþjappa skrár...", L"Prófa safn", L"Bæta í safn...", L"Þjappa í .7z", L"Þjappa í .zip",
          L"Vafra...", L"Í lagi", L"Hætta við", L"Loka", L"Hlé", L"Halda áfram", L"Bakgrunnur", L"Hraði:", L"Eftir:",
          L"WinZ v5.1.0 Uppsetning", L"Setja upp", L"Fjarlægja WinZ v5.1.0", L"Fjarlægja", L"WinZ Stillingar", L"Virkja && Tákn", L"Um WinZ & Uppfærsla", L"Athuga", L"Sækja && Setja upp" },

        // 32. Estonian (Estonia)
        { L"et", L"Eesti — Estonian (Estonia)",
          L"WinZ — Arhiivihaldur", L"Ava", L"Lisa", L"Paki lahti", L"Testi", L"Kustuta", L"Teave", L"Seaded", L"Teave", L"Uuenda", L"↑ Üles", L"Filtreeri...",
          L"Nimi", L"Suurus", L"Pakitud", L"Suhe", L"Tüüp", L"Muudetud", L"Ülemkaust", L"Kaust", L"Fail",
          L"Ava WinZ-iga", L"Paki lahti siia", L"Paki lahti kausta\\", L"Paki failid lahti...", L"Testi arhiivi", L"Lisa arhiivi...", L"Paki .7z-ks", L"Paki .zip-ks",
          L"Sirvi...", L"OK", L"Loobu", L"Sulge", L"Paus", L"Jätka", L"Taustal", L"Kiirus:", L"Jäänud:",
          L"WinZ v5.1.0 Paigaldus", L"Paigalda", L"Eemalda WinZ v5.1.0", L"Eemalda", L"WinZ Seaded", L"Rakenda && Ikoonid", L"WinZ Teave & Uuendus", L"Kontrolli", L"Laadi alla && Paigalda" },

        // 33. Latvian (Latvia)
        { L"lv", L"Latviešu — Latvian (Latvia)",
          L"WinZ — Arhīvu pārvaldnieks", L"Atvērt", L"Pievienot", L"Izvilkt", L"Pārbaudīt", L"Dzēst", L"Info", L"Iestatījumi", L"Par", L"Atjaunināt", L"↑ Augšup", L"Filtrēt...",
          L"Nosaukums", L"Izmērs", L"Saspiests", L"Attiecība", L"Tips", L"Mainīts", L"Augstākā mape", L"Mape", L"Fails",
          L"Atvērt ar WinZ", L"Izvilkt šeit", L"Izvilkt mapē\\", L"Izvilkt failus...", L"Pārbaudīt arhīvu", L"Pievienot arhīvam...", L"Saspiest uz .7z", L"Saspiest uz .zip",
          L"Pārlūkot...", L"Labi", L"Atcelt", L"Aizvērt", L"Pauze", L"Turpināt", L"Fonā", L"Ātrums:", L"Atlicis:",
          L"WinZ v5.1.0 Instalācija", L"Instalēt", L"Atinstalēt WinZ v5.1.0", L"Atinstalēt", L"WinZ Iestatījumi", L"Lietot && Ikonas", L"Par WinZ & Atjauninājums", L"Pārbaudīt", L"Lejupielādēt && Instalēt" },

        // 34. Lithuanian (Lithuania)
        { L"lt", L"Lietuvių — Lithuanian (Lithuania)",
          L"WinZ — Archyvų tvarkyklė", L"Atidaryti", L"Pridėti", L"Išskleisti", L"Tikrinti", L"Ištrinti", L"Info", L"Nustatymai", L"Apie", L"Atnaujinti", L"↑ Aukštyn", L"Filtruoti...",
          L"Pavadinimas", L"Dydis", L"Suglaudintas", L"Santykis", L"Tipas", L"Pakeista", L"Aukštesnis aplankas", L"Aplankas", L"Failas",
          L"Atidaryti su WinZ", L"Išskleisti čia", L"Išskleisti į aplanką\\", L"Išskleisti failus...", L"Tikrinti archyvą", L"Pridėti į archyvą...", L"Suglaudinti į .7z", L"Suglaudinti į .zip",
          L"Naršyti...", L"Gerai", L"Atšaukti", L"Uždaryti", L"Pristabdyti", L"Tęsti", L"Fone", L"Greitis:", L"Liko:",
          L"WinZ v5.1.0 Diegimas", L"Diegti", L"Pašalinti WinZ v5.1.0", L"Pašalinti", L"WinZ Nustatymai", L"Taikyti && Piktogramos", L"Apie WinZ & Atnaujinimas", L"Tikrinti", L"Atsisiųsti && Diegti" },

        // 35. Croatian (Croatia)
        { L"hr", L"Hrvatski — Croatian (Croatia)",
          L"WinZ — Upravitelj arhiva", L"Otvori", L"Dodaj", L"Raspakiraj", L"Testiraj", L"Izbriši", L"Info", L"Postavke", L"O programu", L"Ažuriraj", L"↑ Gore", L"Filtriraj...",
          L"Naziv", L"Veličina", L"Sažeto", L"Omjer", L"Vrsta", L"Izmijenjeno", L"Nadređena mapa", L"Mapa", L"Datoteka",
          L"Otvori s WinZ", L"Raspakiraj ovdje", L"Raspakiraj u mapu\\", L"Raspakiraj datoteke...", L"Testiraj arhivu", L"Dodaj u arhivu...", L"Sažmi u .7z", L"Sažmi u .zip",
          L"Pregledaj...", L"U redu", L"Odustani", L"Zatvori", L"Pauza", L"Nastavi", L"U pozadini", L"Brzina:", L"Preostalo:",
          L"Instalacija WinZ v5.1.0", L"Instaliraj", L"Deinstaliraj WinZ v5.1.0", L"Deinstaliraj", L"WinZ Postavke", L"Primijeni && Ikone", L"O WinZ & Ažuriranje", L"Provjeri", L"Preuzmi && Instaliraj" },

        // 36. Serbian (Serbia)
        { L"sr", L"Српски — Serbian (Serbia)",
          L"WinZ — Менаџер архива", L"Отвори", L"Додај", L"Распакуј", L"Тестирај", L"Обриши", L"Инфо", L"Подешавања", L"О програму", L"Ажурирај", L"↑ Горе", L"Филтрирај...",
          L"Назив", L"Величина", L"Сажето", L"Однос", L"Тип", L"Измењено", L"Надређена фасцикла", L"Фасцикла", L"Датотека",
          L"Отвори у WinZ", L"Распакуј овде", L"Распакуј у фасциклу\\", L"Распакуј датотеке...", L"Тестирај архиву", L"Додај у архиву...", L"Сажми у .7z", L"Сажми у .zip",
          L"Прегледај...", L"У реду", L"Откажи", L"Затвори", L"Пауза", L"Настави", L"У позадини", L"Брзина:", L"Преостало:",
          L"Инсталација WinZ v5.1.0", L"Инсталирај", L"Деинсталирај WinZ v5.1.0", L"Деинсталирај", L"WinZ Подешавања", L"Примени && Иконе", L"О WinZ & Ажурирање", L"Провери", L"Преузми && Инсталирај" },

        // 37. Slovenian (Slovenia)
        { L"sl", L"Slovenščina — Slovenian (Slovenia)",
          L"WinZ — Upravljalnik arhivov", L"Odpri", L"Dodaj", L"Razširi", L"Preizkusi", L"Izbriši", L"Info", L"Nastavitve", L"O programu", L"Posodobi", L"↑ Gor", L"Filtriraj...",
          L"Ime", L"Velikost", L"Stisnjeno", L"Razmerje", L"Vrsta", L"Spremenjeno", L"Nadrejena mapa", L"Mapa", L"Datoteka",
          L"Odpri z WinZ", L"Razširi tukaj", L"Razširi v mapo\\", L"Razširi datoteke...", L"Preizkusi arhiv", L"Dodaj v arhiv...", L"Stisni v .7z", L"Stisni v .zip",
          L"Prebrskaj...", L"V redu", L"Prekliči", L"Zapri", L"Premor", L"Nadaljuj", L"V ozadju", L"Hitrost:", L"Preostalo:",
          L"Namestitev WinZ v5.1.0", L"Namesti", L"Odstrani WinZ v5.1.0", L"Odstrani", L"WinZ Nastavitve", L"Uporabi && Ikone", L"O WinZ & Posodobitev", L"Preveri", L"Prenesi && Namesti" },

        // 38. Bosnian (Bosnia and Herzegovina)
        { L"bs", L"Bosanski — Bosnian (Bosnia & Herzegovina)",
          L"WinZ — Upravitelj arhiva", L"Otvori", L"Dodaj", L"Raspakuj", L"Testiraj", L"Obriši", L"Info", L"Postavke", L"O programu", L"Ažuriraj", L"↑ Gore", L"Filtriraj...",
          L"Naziv", L"Veličina", L"Sažeto", L"Omjer", L"Tip", L"Izmijenjeno", L"Nadređeni folder", L"Folder", L"Datoteka",
          L"Otvori s WinZ", L"Raspakuj ovdje", L"Raspakuj u folder\\", L"Raspakuj datoteke...", L"Testiraj arhivu", L"Dodaj u arhivu...", L"Sažmi u .7z", L"Sažmi u .zip",
          L"Pregledaj...", L"U redu", L"Otkaži", L"Zatvori", L"Pauza", L"Nastavi", L"Pozadina", L"Brzina:", L"Preostalo:",
          L"Instalacija WinZ v5.1.0", L"Instaliraj", L"Deinstaliraj WinZ v5.1.0", L"Deinstaliraj", L"WinZ Postavke", L"Primijeni && Ikone", L"O WinZ & Ažuriranje", L"Provjeri", L"Preuzmi && Instaliraj" },

        // 39. Macedonian (North Macedonia)
        { L"mk", L"Македонски — Macedonian (North Macedonia)",
          L"WinZ — Архиватор", L"Отвори", L"Додај", L"Отпакувај", L"Тестирај", L"Избриши", L"Инфо", L"Поставки", L"За програмата", L"Ажурирај", L"↑ Горе", L"Филтер...",
          L"Име", L"Големина", L"Спакувано", L"Сооднос", L"Тип", L"Изменето", L"Горна папка", L"Папка", L"Датотека",
          L"Отвори со WinZ", L"Отпакувај тука", L"Отпакувај во папка\\", L"Отпакувај датотеки...", L"Тестирај архива", L"Додај во архива...", L"Компресирај во .7z", L"Компресирај во .zip",
          L"Прелистај...", L"ОК", L"Откажи", L"Затвори", L"Пауза", L"Продолжи", L"Во позадина", L"Брзина:", L"Преостанува:",
          L"Инсталација WinZ v5.1.0", L"Инсталирај", L"Деинсталирај WinZ v5.1.0", L"Деинсталирај", L"WinZ Поставки", L"Примени && Икони", L"За WinZ & Ажурирање", L"Провери", L"Преземи && Инсталирај" },

        // 40. Albanian (Albania / Kosovo)
        { L"sq", L"Shqip — Albanian (Albania)",
          L"WinZ — Menaxhues arkivash", L"Hap", L"Shto", L"Nxirr", L"Testo", L"Fshi", L"Info", L"Cilësimet", L"Rreth", L"Përditëso", L"↑ Lart", L"Filtro...",
          L"Emri", L"Madhësia", L"Kompresuar", L"Raporti", L"Lloji", L"Modifikuar", L"Dosja prind", L"Dosje", L"Skedar",
          L"Hap me WinZ", L"Nxirr këtu", L"Nxirr në dosje\\", L"Nxirr skedarët...", L"Testo arkivën", L"Shto në arkivë...", L"Kompreso në .7z", L"Kompreso në .zip",
          L"Shfleto...", L"OK", L"Anulo", L"Mbyll", L"Pauzë", L"Vazhdo", L"Në sfond", L"Shpejtësia:", L"Mbetur:",
          L"Instalimi WinZ v5.1.0", L"Instalo", L"Çinstalo WinZ v5.1.0", L"Çinstalo", L"Cilësimet WinZ", L"Zbato && Ikonat", L"Rreth WinZ & Përditësim", L"Kontrollo", L"Shkarko && Instalo" },

        // 41. Belarusian (Belarus)
        { L"be", L"Беларуская — Belarusian (Belarus)",
          L"WinZ — Архіватар", L"Адкрыць", L"Дадаць", L"Распакаваць", L"Праверыць", L"Выдаліць", L"Інфа", L"Налады", L"Аб праграме", L"Абнавіць", L"↑ Уверх", L"Фільтр...",
          L"Імя", L"Памер", L"Сціснуты", L"Ступень", L"Тып", L"Зменены", L"Бацькоўская папка", L"Папка", L"Файл",
          L"Адкрыць у WinZ", L"Распакаваць сюды", L"Распакаваць у папку\\", L"Распакаваць файлы...", L"Праверыць архіў", L"Дадаць у архіў...", L"Сціснуць у .7z", L"Сціснуць у .zip",
          L"Агляд...", L"ОК", L"Скасаваць", L"Закрыць", L"Паўза", L"Працягнуць", L"У фоне", L"Хуткасць:", L"Засталося:",
          L"Усталёўка WinZ v5.1.0", L"Усталяваць", L"Выдаленне WinZ v5.1.0", L"Выдаліць", L"Налады WinZ", L"Ужыць && Значкі", L"Аб WinZ & Абнаўленне", L"Праверыць", L"Спампаваць && Усталяваць" },

        // 42. Georgian (Georgia)
        { L"ka", L"ქართული — Georgian (Georgia)",
          L"WinZ — არქივების მენეჯერი", L"გახსნა", L"დამატება", L"ამოღება", L"შემოწმება", L"წაშლა", L"ინფო", L"პარამეტრები", L"შესახებ", L"განახლება", L"↑ ზევით", L"ფილტრი...",
          L"სახელი", L"ზომა", L"შეკუმშული", L"თანაფარდობა", L"ტიპი", L"შეცვლილია", L"მშობელი საქაღალდე", L"საქაღალდე", L"ფაილი",
          L"გახსნა WinZ-ით", L"ამოღება აქ", L"ამოღება საქაღალდეში\\", L"ფაილების ამოღება...", L"არქივის შემოწმება", L"არქივში დამატება...", L"შეკუმშვა .7z-ში", L"შეკუმშვა .zip-ში",
          L"არჩევა...", L"კარგი", L"გაუქმება", L"დახურვა", L"პაუზა", L"გაგრძელება", L"ფონზე", L"სიჩქარე:", L"დარჩა:",
          L"WinZ v5.1.0 ინსტალაცია", L"ინსტალაცია", L"WinZ v5.1.0 წაშლა", L"წაშლა", L"WinZ პარამეტრები", L"გამოყენება && ხატულები", L"WinZ-ის შესახებ & განახლება", L"შემოწმება", L"ჩამოტვირთვა && ინსტალაცია" },

        // 43. Armenian (Armenia)
        { L"hy", L"Հայերեն — Armenian (Armenia)",
          L"WinZ — Արխիվների կառավարիչ", L"Բացել", L"Ավելացնել", L"Ապաարխիվացնել", L"Ստուգել", L"Ջնջել", L"Տեղեկություն", L"Կարգավորումներ", L"Մասին", L"Թարմացնել", L"↑ Վերև", L"Զտել...",
          L"Անուն", L"Չափ", L"Սեղմված", L"Հարաբերակցություն", L"Տեսակ", L"Փոփոխված", L"Վերին թղթապանակ", L"Թղթապանակ", L"Ֆայլ",
          L"Բացել WinZ-ով", L"Ապաարխիվացնել այստեղ", L"Ապաարխիվացնել թղթապանակում\\", L"Ապաարխիվացնել...", L"Ստուգել արխիվը", L"Ավելացնել արխիվ...", L"Սեղմել .7z", L"Սեղմել .zip",
          L"Ընտրել...", L"Լավ", L"Չեղարկել", L"Փակել", L"Դադար", L"Շարունակել", L"Ֆոնային", L"Արագություն:", L"Մնացել է:",
          L"WinZ v5.1.0 Տեղադրում", L"Տեղադրել", L"Հեռացնել WinZ v5.1.0", L"Հեռացնել", L"WinZ Կարգավորումներ", L"Կիրառել && Պատկերակներ", L"WinZ-ի մասին & Թարմացում", L"Ստուգել", L"Ներբեռնել && Տեղադրել" },

        // 44. Azerbaijani (Azerbaijan)
        { L"az", L"Azərbaycan — Azerbaijani (Azerbaijan)",
          L"WinZ — Arxiv meneceri", L"Aç", L"Əlavə et", L"Çıxar", L"Yoxla", L"Sil", L"Məlumat", L"Ayarlar", L"Haqqında", L"Yenilə", L"↑ Yuxarı", L"Süzgəc...",
          L"Ad", L"Ölçü", L"Sıxılmış", L"Nisbət", L"Növ", L"Dəyişdirilib", L"Üst qovluq", L"Qovluq", L"Fayl",
          L"WinZ ilə aç", L"Buraya çıxar", L"Qovluğa çıxar\\", L"Faylları çıxar...", L"Arxivi yoxla", L"Arxivə əlavə et...", L".7z olaraq sıx", L".zip olaraq sıx",
          L"Seç...", L"OK", L"Ləğv et", L"Bağla", L"Fasilə", L"Davam et", L"Arxa plan", L"Sürət:", L"Qalan:",
          L"WinZ v5.1.0 Quraşdırma", L"Quraşdır", L"WinZ v5.1.0 Sil", L"Sil", L"WinZ Ayarları", L"Tətbiq et && Nişanlar", L"WinZ Haqqında & Yeniləmə", L"Yoxla", L"Yüklə && Quraşdır" },

        // 45. Kazakh (Kazakhstan)
        { L"kk", L"Қазақша — Kazakh (Kazakhstan)",
          L"WinZ — Мұрағаттаушы", L"Ашу", L"Қосу", L"Шығару", L"Тексеру", L"Жою", L"Ақпарат", L"Баптаулар", L"Туралы", L"Жаңарту", L"↑ Жоғары", L"Сүзгі...",
          L"Атауы", L"Өлшемі", L"Қысылған", L"Қатынасы", L"Түрі", L"Өзгертілді", L"Жоғарғы қалта", L"Қалта", L"Файл",
          L"WinZ арқылы ашу", L"Осында шығару", L"Қалтаға шығару\\", L"Файлдарды шығару...", L"Мұрағатты тексеру", L"Мұрағатқа қосу...", L".7z түрінде қысу", L".zip түрінде қысу",
          L"Шолу...", L"ОК", L"Бас тарту", L"Жабу", L"Кідірту", L"Жалғастыру", L"Фонда", L"Жылдамдық:", L"Қалды:",
          L"WinZ v5.1.0 Орнату", L"Орнату", L"WinZ v5.1.0 Жою", L"Жою", L"WinZ Баптаулары", L"Қолдану && Белгішелер", L"WinZ Туралы & Жаңарту", L"Тексеру", L"Жүктеу && Орнату" },

        // 46. Uzbek (Uzbekistan)
        { L"uz", L"Oʻzbekcha — Uzbek (Uzbekistan)",
          L"WinZ — Arxiv boshqaruvchisi", L"Ochish", L"Qoʻshish", L"Chiqarish", L"Tekshirish", L"Oʻchirish", L"Maʼlumot", L"Sozlamalar", L"Haqida", L"Yangilash", L"↑ Yuqoriga", L"Filtr...",
          L"Nomi", L"Hajmi", L"Siqilgan", L"Nisbat", L"Turi", L"Oʻzgartirilgan", L"Yuqori jild", L"Jild", L"Fayl",
          L"WinZ bilan ochish", L"Shu yerga chiqarish", L"Jildga chiqarish\\", L"Fayllarni chiqarish...", L"Arxivni tekshirish", L"Arxivga qoʻshish...", L".7z ga siqish", L".zip ga siqish",
          L"Koʻrish...", L"OK", L"Bekor qilish", L"Yopish", L"Toʻxtatish", L"Davom etish", L"Fonda", L"Tezlik:", L"Qoldi:",
          L"WinZ v5.1.0 Oʻrnatish", L"Oʻrnatish", L"WinZ v5.1.0 Oʻchirish", L"Oʻchirish", L"WinZ Sozlamalari", L"Qoʻllash && Belgilar", L"WinZ Haqida & Yangilash", L"Tekshirish", L"Yuklab olish && Oʻrnatish" },

        // 47. Turkmen (Turkmenistan)
        { L"tk", L"Türkmençe — Turkmen (Turkmenistan)",
          L"WinZ — Arhiw dolandyryjy", L"Aç", L"Goş", L"Çykar", L"Barla", L"Poz", L"Maglumat", L"Sazlamalar", L"Barada", L"Täzele", L"↑ Ýokary", L"Süzgüç...",
          L"Ady", L"Ölçegi", L"Gysylan", L"Gatnaşyk", L"Görnüşi", L"Üýtgedilen", L"Ýokarky bukja", L"Bukja", L"Faýl",
          L"WinZ bilen aç", L"Şu ýere çykar", L"Bukja çykar\\", L"Faýllary çykar...", L"Arhiwi barla", L"Arhiwe goş...", L".7z görnüşinde gys", L".zip görnüşinde gys",
          L"Gözle...", L"Bolýar", L"Ýatyr", L"Ýap", L"Duruz", L"Dowam et", L"Arka fon", L"Tizlik:", L"Galan:",
          L"WinZ v5.1.0 Gurnamak", L"Gurna", L"WinZ v5.1.0 Pozmak", L"Poz", L"WinZ Sazlamalary", L"Ulan && Nyşanlar", L"WinZ Barada & Täzeleme", L"Barla", L"Ýükle && Gurna" },

        // 48. Kyrgyz (Kyrgyzstan)
        { L"ky", L"Кыргызча — Kyrgyz (Kyrgyzstan)",
          L"WinZ — Архив башкаруучу", L"Ачуу", L"Кошуу", L"Чыгаруу", L"Текшерүү", L"Өчүрүү", L"Маалымат", L"Жөндөөлөр", L"Жөнүндө", L"Жаңыртуу", L"↑ Жогору", L"Чыпка...",
          L"Аты", L"Өлчөмү", L"Кысылган", L"Катышы", L"Түрү", L"Өзгөртүлгөн", L"Жогорку папка", L"Папка", L"Файл",
          L"WinZ менен ачуу", L"Бул жерге чыгаруу", L"Папкага чыгаруу\\", L"Файлдарды чыгаруу...", L"Архивди текшерүү", L"Архивге кошуу...", L".7z кысуу", L".zip кысуу",
          L"Тандоо...", L"ОК", L"Жокко чыгаруу", L"Жабуу", L"Тыным", L"Улантуу", L"Фондо", L"Ылдамдык:", L"Калды:",
          L"WinZ v5.1.0 Орнотуу", L"Орнотуу", L"WinZ v5.1.0 Өчүрүү", L"Өчүрүү", L"WinZ Жөндөөлөрү", L"Колдонуу && Белгилер", L"WinZ Жөнүндө & Жаңыртуу", L"Текшерүү", L"Жүктөө && Орнотуу" },

        // 49. Tajik (Tajikistan)
        { L"tg", L"Тоҷикӣ — Tajik (Tajikistan)",
          L"WinZ — Мудири бойгонӣ", L"Кушодан", L"Илова", L"Баровардан", L"Санҷиш", L"Нест кардан", L"Маълумот", L"Танзимот", L"Дар бораи", L"Навсозӣ", L"↑ Боло", L"Филтр...",
          L"Ном", L"Андоза", L"Фишурда", L"Таносуб", L"Навъ", L"Тағйирёфта", L"Ҷузвдони боло", L"Ҷузвдон", L"Файл",
          L"Кушодан бо WinZ", L"Баровардан дар ин ҷо", L"Баровардан ба ҷузвдон\\", L"Баровардани файлҳо...", L"Санҷиши бойгонӣ", L"Илова ба бойгонӣ...", L"Фишурдан ба .7z", L"Фишурдан ба .zip",
          L"Интихоб...", L"Хуб", L"Бекор", L"Пӯшидан", L"Таваққуф", L"Идома", L"Дар пасзамина", L"Суръат:", L"Боқимонда:",
          L"Насби WinZ v5.1.0", L"Насб кардан", L"Ҳазфи WinZ v5.1.0", L"Ҳазф кардан", L"Танзимоти WinZ", L"Татбиқ && Нишонаҳо", L"Дар бораи WinZ & Навсозӣ", L"Санҷиш", L"Боргирӣ && Насб" },

        // 50. Mongolian (Mongolia)
        { L"mn", L"Монгол — Mongolian (Mongolia)",
          L"WinZ — Архивын менежер", L"Нээх", L"Нэмэх", L"Задлах", L"Шалгах", L"Устгах", L"Мэдээлэл", L"Тохиргоо", L"Тухай", L"Шинэчлэх", L"↑ Дээш", L"Шүүх...",
          L"Нэр", L"Хэмжээ", L"Шахсан", L"Харьцаа", L"Төрөл", L"Өөрчилсөн", L"Эх хавтас", L"Хавтас", L"Файл",
          L"WinZ-ээр нээх", L"Энд задлах", L"Хавтас руу задлах\\", L"Файлууд задлах...", L"Архив шалгах", L"Архивт нэмэх...", L".7z болгон шахах", L".zip болгон шахах",
          L"Сонгох...", L"ОК", L"Цуцлах", L"Хаах", L"Түр зогсоох", L"Үргэлжлүүлэх", L"Ард ажиллуулах", L"Хурд:", L"Үлдсэн:",
          L"WinZ v5.1.0 Суулгах", L"Суулгах", L"WinZ v5.1.0 Устгах", L"Устгах", L"WinZ Тохиргоо", L"Хэрэглэх && Дүрс", L"WinZ Тухай & Шинэчлэл", L"Шалгах", L"Татах && Суулгах" },

        // 51. Malay (Malaysia / Brunei / Singapore)
        { L"ms", L"Bahasa Melayu — Malay (Malaysia)",
          L"WinZ — Pengurus Arkib", L"Buka", L"Tambah", L"Ekstrak", L"Uji", L"Padam", L"Info", L"Tetapan", L"Perihal", L"Kemas kini", L"↑ Atas", L"Tapis fail...",
          L"Nama", L"Saiz", L"Dimampat", L"Nisbah", L"Jenis", L"Diubah", L"Folder induk", L"Folder", L"Fail",
          L"Buka dengan WinZ", L"Ekstrak di sini", L"Ekstrak ke folder\\", L"Ekstrak fail...", L"Uji arkib", L"Tambah ke arkib...", L"Mampat pantas ke .7z", L"Mampat pantas ke .zip",
          L"Semak imbas...", L"OK", L"Batal", L"Tutup", L"Jeda", L"Sambung", L"Latar belakang", L"Kelajuan:", L"Baki:",
          L"Pemasangan WinZ v5.1.0", L"Pasang", L"Nyahpasang WinZ v5.1.0", L"Nyahpasang", L"Tetapan WinZ", L"Guna && Ikon", L"Perihal WinZ & Kemas kini", L"Semak", L"Muat turun && Pasang" },

        // 52. Filipino / Tagalog (Philippines)
        { L"fil", L"Filipino — Tagalog (Philippines)",
          L"WinZ — Tagapamahala ng Arkibo", L"Buksan", L"Idagdag", L"I-extract", L"Suriin", L"Burahin", L"Impormasyon", L"Mga Setting", L"Tungkol", L"I-update", L"↑ Taas", L"I-filter...",
          L"Pangalan", L"Laki", L"Naka-compress", L"Rasyo", L"Uri", L"Binago", L"Pangunahing folder", L"Folder", L"File",
          L"Buksan gamit ang WinZ", L"I-extract dito", L"I-extract sa folder\\", L"I-extract ang mga file...", L"Suriin ang arkibo", L"Idagdag sa arkibo...", L"I-compress sa .7z", L"I-compress sa .zip",
          L"Mag-browse...", L"OK", L"Kanselahin", L"Isara", L"I-pause", L"Ipagpatuloy", L"Background", L"Bilis:", L"Natitira:",
          L"Pag-install ng WinZ v5.1.0", L"I-install", L"I-uninstall ang WinZ v5.1.0", L"I-uninstall", L"Mga Setting ng WinZ", L"Ilapat && Mga Icon", L"Tungkol sa WinZ & Update", L"Suriin", L"I-download && I-install" },

        // 53. Burmese (Myanmar)
        { L"my", L"မြန်မာ — Burmese (Myanmar)",
          L"WinZ — ဖိုင်ချုံ့စနစ်", L"ဖွင့်ရန်", L"ချုံ့ရန်", L"ဖြည်ရန်", L"စစ်ဆေးရန်", L"ဖျက်ရန်", L"အချက်အလက်", L"ဆက်တင်များ", L"အကြောင်း", L"အပ်ဒိတ်", L"↑ အပေါ်", L"စစ်ထုတ်ရန်...",
          L"အမည်", L"အရွယ်အစား", L"ချုံ့ပြီး", L"အချိုး", L"အမျိုးအစား", L"ပြင်ဆင်ချိန်", L"မိဘဖိုလ်ဒါ", L"ဖိုလ်ဒါ", L"ဖိုင်",
          L"WinZ ဖြင့်ဖွင့်ရန်", L"ဤနေရာတွင်ဖြည်ရန်", L"ဖိုလ်ဒါထဲဖြည်ရန်\\", L"ဖိုင်များဖြည်ရန်...", L"စစ်ဆေးရန်", L"ချုံ့ဖိုင်ထဲထည့်ရန်...", L".7z ချုံ့ရန်", L".zip ချုံ့ရန်",
          L"ရှာရန်...", L"အိုကေ", L"ပယ်ဖျက်", L"ပိတ်ရန်", L"ခေတ္တရပ်", L"ဆက်လုပ်", L"နောက်ခံ", L"မြန်နှုန်း:", L"ကျန်ချိန်:",
          L"WinZ v5.1.0 တပ်ဆင်ရန်", L"တပ်ဆင်ရန်", L"WinZ v5.1.0 ဖြုတ်ရန်", L"ဖြုတ်ရန်", L"WinZ ဆက်တင်များ", L"အသုံးပြု && အိုင်ကွန်", L"WinZ အကြောင်း & အပ်ဒိတ်", L"စစ်ဆေး", L"ဒေါင်းလုဒ် && တပ်ဆင်" },

        // 54. Khmer (Cambodia)
        { L"km", L"ភាសាខ្មែរ — Khmer (Cambodia)",
          L"WinZ — កម្មវិធីបង្ហាប់ឯកសារ", L"បើក", L"បង្ហាប់", L"ពន្លា", L"សាកល្បង", L"លុប", L"ព័ត៌មាន", L"ការកំណត់", L"អំពី", L"ធ្វើបច្ចុប្បន្នភាព", L"↑ ឡើង", L"ត្រងឯកសារ...",
          L"ឈ្មោះ", L"ទំហំ", L"បានបង្ហាប់", L"សមាមាត្រ", L"ប្រភេទ", L"បានកែប្រែ", L"ថតមេ", L"ថត", L"ឯកសារ",
          L"បើកជាមួយ WinZ", L"ពន្លានៅទីនេះ", L"ពន្លាទៅក្នុងថត\\", L"ពន្លាឯកសារ...", L"ពិនិត្យឯកសារបង្ហាប់", L"បន្ថែមទៅឯកសារបង្ហាប់...", L"បង្ហាប់ជា .7z", L"បង្ហាប់ជា .zip",
          L"រុករក...", L"យល់ព្រម", L"បោះបង់", L"បិទ", L"ផ្អាក", L"បន្ត", L"ផ្ទៃខាងក្រោយ", L"ល្បឿន:", L"នៅសល់:",
          L"ដំឡើង WinZ v5.1.0", L"ដំឡើង", L"លុប WinZ v5.1.0", L"លុបចេញ", L"ការកំណត់ WinZ", L"អនុវត្ត && រូបតំណាង", L"អំពី WinZ & បច្ចុប្បន្នភាព", L"ពិនិត្យ", L"ទាញយក && ដំឡើង" },

        // 55. Lao (Laos)
        { L"lo", L"ລາວ — Lao (Laos)",
          L"WinZ — ໂປຣແກຣມບີບອັດໄຟລ໌", L"ເປີດ", L"ບີບອັດ", L"ແຕກໄຟລ໌", L"ທົດສອບ", L"ລຶບ", L"ຂໍ້ມູນ", L"ຕັ້ງຄ່າ", L"ກ່ຽວກັບ", L"ອັບເດດ", L"↑ ຂຶ້ນ", L"ກັ່ນຕອງ...",
          L"ຊື່", L"ຂະໜາດ", L"ບີບອັດແລ້ວ", L"ອັດຕາສ່ວນ", L"ປະເພດ", L"ແກ້ໄຂລ່າສຸດ", L"ໂຟນເດີແມ່", L"ໂຟນເດີ", L"ໄຟລ໌",
          L"ເປີດດ້ວຍ WinZ", L"ແຕກໄຟລ໌ທີ່ນີ້", L"ແຕກໄຟລ໌ໃສ່ໂຟນເດີ\\", L"ແຕກໄຟລ໌...", L"ກວດສອບ", L"ເພີ່ມໃສ່ໄຟລ໌ບີບອັດ...", L"ບີບອັດເປັນ .7z", L"ບີບອັດເປັນ .zip",
          L"ເລືອກ...", L"ຕົກລົງ", L"ຍົກເລີກ", L"ປິດ", L"ຢຸດຊົ່ວຄາວ", L"ສືບຕໍ່", L"ພື້ນຫຼັງ", L"ຄວາມໄວ:", L"ເຫຼືອ:",
          L"ຕິດຕັ້ງ WinZ v5.1.0", L"ຕິດຕັ້ງ", L"ຖອນການຕິດຕັ້ງ WinZ v5.1.0", L"ຖອນການຕິດຕັ້ງ", L"ຕັ້ງຄ່າ WinZ", L"ນຳໃຊ້ && ໄອຄອນ", L"ກ່ຽວກັບ WinZ & ອັບເດດ", L"ກວດສອບ", L"ດາວໂຫຼດ && ຕິດຕັ້ງ" },

        // 56. Bengali (Bangladesh / India)
        { L"bn", L"বাংলা — Bengali (Bangladesh)",
          L"WinZ — আর্কাইভ ম্যানেজার", L"খুলুন", L"যোগ করুন", L"এক্সট্র্যাক্ট", L"পরীক্ষা", L"মুছুন", L"তথ্য", L"সেটিংস", L"সম্পর্কে", L"আপডেট", L"↑ উপরে", L"ফিল্টার...",
          L"নাম", L"আকার", L"সংকুচিত", L"অনুপাত", L"ধরন", L"পরিবর্তিত", L"মূল ফোল্ডার", L"ফোল্ডার", L"ফাইল",
          L"WinZ দিয়ে খুলুন", L"এখানে এক্সট্র্যাক্ট", L"ফোল্ডারে এক্সট্র্যাক্ট\\", L"ফাইল এক্সট্র্যাক্ট...", L"আর্কাইভ পরীক্ষা", L"আর্কাইভে যোগ করুন...", L".7z এ সংকুচিত করুন", L".zip এ সংকুচিত করুন",
          L"ব্রাউজ...", L"ঠিক আছে", L"বাতিল", L"বন্ধ", L"বিরতি", L"চালিয়ে যান", L"পটভূমি", L"গতি:", L"বাকি:",
          L"WinZ v5.1.0 ইনস্টলার", L"ইনস্টল করুন", L"WinZ v5.1.0 আনইনস্টল", L"আনইনস্টল", L"WinZ সেটিংস", L"প্রয়োগ && আইকন", L"WinZ সম্পর্কে & আপডেট", L"পরীক্ষা করুন", L"ডাউনলোড && ইনস্টল" },

        // 57. Urdu (Pakistan)
        { L"ur", L"اردو — Urdu (Pakistan)",
          L"WinZ — آرکائیو مینیجر", L"کھولیں", L"شامل کریں", L"نکالیں", L"جانچیں", L"حذف کریں", L"معلومات", L"ترتیبات", L"متعلق", L"اپ ڈیٹ", L"↑ اوپر", L"فلٹر...",
          L"نام", L"سائز", L"کمپریسڈ", L"تناسب", L"قسم", L"ترمیم شدہ", L"بنیادی فولڈر", L"فولڈر", L"فائل",
          L"WinZ سے کھولیں", L"یہاں نکالیں", L"فولڈر میں نکالیں\\", L"فائلیں نکالیں...", L"آرکائیو جانچیں", L"آرکائیو میں شامل کریں...", L".7z میں کمپریس کریں", L".zip میں کمپریس کریں",
          L"براؤز...", L"ٹھیک ہے", L"منسوخ", L"بند کریں", L"روکیں", L"جاری رکھیں", L"پس منظر", L"رفتار:", L"باقی:",
          L"WinZ v5.1.0 انسٹال", L"انسٹال کریں", L"WinZ v5.1.0 ان انسٹال", L"ان انسٹال", L"WinZ ترتیبات", L"لاگو کریں && آئیکنز", L"WinZ متعلق & اپ ڈیٹ", L"جانچیں", L"ڈاؤن لوڈ && انسٹال" },

        // 58. Nepali (Nepal)
        { L"ne", L"नेपाली — Nepali (Nepal)",
          L"WinZ — आर्काइभ प्रबन्धक", L"खोल्नुहोस्", L"थप्नुहोस्", L"निकाल्नुहोस्", L"परीक्षण", L"मेटाउनुहोस्", L"जानकारी", L"सेटिङहरू", L"बारेमा", L"अपडेट", L"↑ माथि", L"फिल्टर...",
          L"नाम", L"आकार", L"संकुचित", L"अनुपात", L"प्रकार", L"परिमार्जित", L"माथिल्लो फोल्डर", L"फोल्डर", L"फाइल",
          L"WinZ मा खोल्नुहोस्", L"यहाँ निकाल्नुहोस्", L"फोल्डरमा निकाल्नुहोस्\\", L"फाइलहरू निकाल्नुहोस्...", L"आर्काइभ जाँच्नुहोस्", L"आर्काइभमा थप्नुहोस्...", L".7z मा संकुचित", L".zip मा संकुचित",
          L"ब्राउज...", L"ठीक छ", L"रद्द गर्नुहोस्", L"बन्द गर्नुहोस्", L"रोक्नुहोस्", L"जारी राख्नुहोस्", L"पृष्ठभूमि", L"गति:", L"बाँकी:",
          L"WinZ v5.1.0 स्थापना", L"स्थापना गर्नुहोस्", L"WinZ v5.1.0 हटाउनुहोस्", L"हटाउनुहोस्", L"WinZ सेटिङहरू", L"लागू && आइकनहरू", L"WinZ बारेमा & अपडेट", L"जाँच्नुहोस्", L"डाउनलोड && स्थापना" },

        // 59. Sinhala (Sri Lanka)
        { L"si", L"සිංහල — Sinhala (Sri Lanka)",
          L"WinZ — සංරක්ෂිත කළමනාකරු", L"විවෘත", L"එකතු කරන්න", L"උපුටන්න", L"පරීක්ෂා", L"මකන්න", L"තොරතුරු", L"සැකසුම්", L"පිළිබඳව", L"යාවත්කාල", L"↑ ඉහළට", L"පෙරන්න...",
          L"නම", L"ප්‍රමාණය", L"සංකෝචිත", L"අනුපාතය", L"වර්ගය", L"වෙනස් කළ", L"මව් ෆෝල්ඩරය", L"ෆෝල්ඩරය", L"ගොනුව",
          L"WinZ සමඟ විවෘත", L"මෙහි උපුටන්න", L"ෆෝල්ඩරයට උපුටන්න\\", L"ගොනු උපුටන්න...", L"පරීක්ෂා කරන්න", L"සංරක්ෂිතයට එකතු...", L".7z ලෙස සංකෝචනය", L".zip ලෙස සංකෝචනය",
          L"පිරික්සන්න...", L"හරි", L"අවලංගු", L"වසන්න", L"විරාමය", L"දිගටම", L"පසුබිම", L"වේගය:", L"ඉතිරි:",
          L"WinZ v5.1.0 ස්ථාපනය", L"ස්ථාපනය", L"WinZ v5.1.0 ඉවත් කිරීම", L"ඉවත් කරන්න", L"WinZ සැකසුම්", L"යොදන්න && අයිකන", L"WinZ පිළිබඳව & යාවත්කාල", L"පරීක්ෂා", L"බාගත && ස්ථාපනය" },

        // 60. Tamil (Sri Lanka / Singapore / India)
        { L"ta", L"தமிழ் — Tamil (Singapore / Sri Lanka)",
          L"WinZ — காப்பக மேலாளர்", L"திற", L"சேர்", L"பிரித்தெடு", L"சோதி", L"நீக்கு", L"தகவல்", L"அமைப்புகள்", L"பற்றி", L"புதுப்பி", L"↑ மேல்", L"வடிகட்டு...",
          L"பெயர்", L"அளவு", L"சுருக்கியது", L"விகிதம்", L"வகை", L"மாற்றியது", L"மூல கோப்புறை", L"கோப்புறை", L"கோப்பு",
          L"WinZ-இல் திற", L"இங்கே பிரித்தெடு", L"கோப்புறையில் பிரித்தெடு\\", L"கோப்புகளை பிரித்தெடு...", L"காப்பகத்தை சோதி", L"காப்பகத்தில் சேர்...", L".7z ஆக சுருக்கு", L".zip ஆக சுருக்கு",
          L"உலாவு...", L"சரி", L"ரத்து", L"மூடு", L"இடைநிறுத்து", L"தொடர்", L"பின்னணி", L"வேகம்:", L"மீதம்:",
          L"WinZ v5.1.0 நிறுவல்", L"நிறுவு", L"WinZ v5.1.0 நீக்கம்", L"நீக்கு", L"WinZ அமைப்புகள்", L"பயன்படுத்து && சின்னங்கள்", L"WinZ பற்றி & புதுப்பிப்பு", L"சோதி", L"பதிவிறக்கு && நிறுவு" },

        // 61. Persian / Farsi (Iran / Afghanistan)
        { L"fa", L"فارسی — Persian (Iran)",
          L"WinZ — مدیر آرشیو", L"باز کردن", L"افزودن", L"استخراج", L"آزمایش", L"حذف", L"اطلاعات", L"تنظیمات", L"درباره", L"به‌روزرسانی", L"↑ بالا", L"فیلتر...",
          L"نام", L"اندازه", L"فشرده", L"نسبت", L"نوع", L"تغییر یافته", L"پوشه والد", L"پوشه", L"فایل",
          L"باز کردن با WinZ", L"استخراج در اینجا", L"استخراج در پوشه\\", L"استخراج فایل‌ها...", L"آزمایش آرشیو", L"افزودن به آرشیو...", L"فشرده‌سازی به .7z", L"فشرده‌سازی به .zip",
          L"مرور...", L"تایید", L"لغو", L"بستن", L"توقف", L"ادامه", L"پس‌زمینه", L"سرعت:", L"باقی‌مانده:",
          L"نصب WinZ v5.1.0", L"نصب", L"حذف WinZ v5.1.0", L"حذف نصب", L"تنظیمات WinZ", L"اعمال && آیکون‌ها", L"درباره WinZ & به‌روزرسانی", L"بررسی", L"دانلود && نصب" },

        // 62. Pashto (Afghanistan)
        { L"ps", L"پښتو — Pashto (Afghanistan)",
          L"WinZ — د ارشيف مدير", L"پرانیستل", L"زیاتول", L"ایستل", L"ازموینه", L"ړنګول", L"معلومات", L"تنظیمات", L"په اړه", L"تازه کول", L"↑ پورته", L"فلټر...",
          L"نوم", L"اندازه", L"فشرده", L"نسبت", L"ډول", L"بدل شوی", L"اصلي پوښۍ", L"پوښۍ", L"فایل",
          L"په WinZ پرانیستل", L"دلته ایستل", L"پوښۍ ته ایستل\\", L"فایلونه ایستل...", L"ارشيف ازموینه", L"ارشيف ته زیاتول...", L".7z ته فشرده", L".zip ته فشرده",
          L"لټون...", L"سمه ده", L"لغوه", L"تړل", L"درول", L"دوام", L"شالید", L"چټکتیا:", L"پاتې:",
          L"د WinZ v5.1.0 نصب", L"نصبول", L"د WinZ v5.1.0 لرې کول", L"لرې کول", L"WinZ تنظیمات", L"پلي کول && نښې", L"د WinZ په اړه & تازه کول", L"کتل", L"ډاونلوډ && نصب" },

        // 63. Hebrew (Israel)
        { L"he", L"עברית — Hebrew (Israel)",
          L"WinZ — מנהל ארכיונים", L"פתח", L"הוסף", L"חלץ", L"בדוק", L"מחק", L"מידע", L"הגדרות", L"אודות", L"עדכון", L"↑ למעלה", L"סינון...",
          L"שם", L"גודל", L"דחוס", L"יחס", L"סוג", L"שונה", L"תיקיית אב", L"תיקייה", L"קובץ",
          L"פתח עם WinZ", L"חלץ לכאן", L"חלץ לתיקייה\\", L"חלץ קבצים...", L"בדוק ארכיון", L"הוסף לארכיון...", L"דחוס ל-.7z", L"דחוס ל-.zip",
          L"עיון...", L"אישור", L"ביטול", L"סגור", L"השהה", L"המשך", L"ברקע", L"מהירות:", L"נותר:",
          L"התקנת WinZ v5.1.0", L"התקן", L"הסרת WinZ v5.1.0", L"הסר", L"הגדרות WinZ", L"החל && סמלים", L"אודות WinZ & עדכון", L"בדוק", L"הורד && התקן" },

        // 64. Swahili (Kenya / Tanzania / Uganda)
        { L"sw", L"Kiswahili — Swahili (Kenya / Tanzania)",
          L"WinZ — Kidhibiti Kumbukumbu", L"Fungua", L"Ongeza", L"Toa", L"Jaribu", L"Futa", L"Maelezo", L"Mipangilio", L"Kuhusu", L"Sasisha", L"↑ Juu", L"Chuja...",
          L"Jina", L"Ukubwa", L"Imebanwa", L"Uwiano", L"Aina", L"Imebadilishwa", L"Folda kuu", L"Folda", L"Faili",
          L"Fungua na WinZ", L"Toa hapa", L"Toa kwenye folda\\", L"Toa faili...", L"Jaribu kumbukumbu", L"Ongeza kwenye kumbukumbu...", L"Bana kuwa .7z", L"Bana kuwa .zip",
          L"Vinjari...", L"Sawa", L"Ghairi", L"Funga", L"Sitisha", L"Endelea", L"Chini chini", L"Kasi:", L"Imebaki:",
          L"Usakinishaji WinZ v5.1.0", L"Sakinisha", L"Ondoa WinZ v5.1.0", L"Ondoa", L"Mipangilio ya WinZ", L"Tumia && Aikoni", L"Kuhusu WinZ & Sasisho", L"Angalia", L"Pakua && Sakinisha" },

        // 65. Amharic (Ethiopia)
        { L"am", L"አማርኛ — Amharic (Ethiopia)",
          L"WinZ — የፋይል መጭመቂያ", L"ክፈት", L"ጨምር", L"አውጣ", L"ፈትሽ", L"ሰርዝ", L"መረጃ", L"ቅንብሮች", L"ስለ", L"አዘምን", L"↑ ወደ ላይ", L"አጣራ...",
          L"ስም", L"መጠን", L"የታመቀ", L"ሬሾ", L"ዓይነት", L"የተሻሻለ", L"ዋና አቃፊ", L"አቃፊ", L"ፋይል",
          L"በWinZ ክፈት", L"እዚህ አውጣ", L"ወደ አቃፊ አውጣ\\", L"ፋይሎችን አውጣ...", L"ፋይል ፈትሽ", L"ወደ መዝገብ ጨምር...", L"ወደ .7z ጭመቅ", L"ወደ .zip ጭመቅ",
          L"አስስ...", L"እሺ", L"ሰርዝ", L"ዝጋ", L"ለአፍታ አቁም", L"ቀጥል", L"በጀርባ", L"ፍጥነት:", L"የቀረው:",
          L"WinZ v5.1.0 ጭነት", L"ጫን", L"WinZ v5.1.0 አራግፍ", L"አራግፍ", L"WinZ ቅንብሮች", L"ተግብር && አዶዎች", L"ስለ WinZ & ማዘመኛ", L"ፈትሽ", L"አውርድ && ጫን" },

        // 66. Somali (Somalia)
        { L"so", L"Soomaali — Somali (Somalia)",
          L"WinZ — Maareeyaha Kaydka", L"Fur", L"Ku dar", L"Soo saar", L"Tijaabi", L"Tirtir", L"Macluumaad", L"Dejinta", L"Ku saabsan", L"Cusbooneysii", L"↑ Kor", L"Shaandhee...",
          L"Magac", L"Cabbir", L"La cadaadiyay", L"Saami", L"Nooc", L"La beddelay", L"Galka sare", L"Gal", L"Fayl",
          L"Ku fur WinZ", L"Halkan ku soo saar", L"U soo saar galka\\", L"Soo saar faylasha...", L"Tijaabi kaydka", L"Ku dar kaydka...", L"Ku cadaadi .7z", L"Ku cadaadi .zip",
          L"Baadh...", L"Haa", L"Jooji", L"Xir", L"Haki", L"Sii wad", L"Gadaal", L"Xawaare:", L"Haray:",
          L"Rakibidda WinZ v5.1.0", L"Rakib", L"Ka saar WinZ v5.1.0", L"Ka saar", L"Dejinta WinZ", L"Codso && Astaamo", L"Ku saabsan WinZ & Cusbooneysiin", L"Hubi", L"Soo deji && Rakib" },

        // 67. Afrikaans (South Africa / Namibia)
        { L"af", L"Afrikaans — Afrikaans (South Africa)",
          L"WinZ — Argiefbestuurder", L"Open", L"Voeg by", L"Pak uit", L"Toets", L"Skrap", L"Inligting", L"Instellings", L"Oor", L"Werk by", L"↑ Op", L"Filtreer...",
          L"Naam", L"Grootte", L"Ingepak", L"Verhouding", L"Tipe", L"Gewysig", L"Boonste gids", L"Gids", L"Lêer",
          L"Open met WinZ", L"Pak hier uit", L"Pak uit na gids\\", L"Pak lêers uit...", L"Toets argief", L"Voeg by argief...", L"Pak saam na .7z", L"Pak saam na .zip",
          L"Blaai...", L"OK", L"Kanselleer", L"Sluit", L"Onderbreek", L"Hervat", L"Agtergrond", L"Spoed:", L"Oorblywend:",
          L"WinZ v5.1.0 Opstelling", L"Installeer", L"Verwyder WinZ v5.1.0", L"Verwyder", L"WinZ Instellings", L"Pas toe && Ikone", L"Oor WinZ & Opdatering", L"Kontroleer", L"Laai af && Installeer" },

        // 68. Maltese (Malta)
        { L"mt", L"Malti — Maltese (Malta)",
          L"WinZ — Maniġer tal-Arkivji", L"Iftaħ", L"Żid", L"Estraġġi", L"Ittestja", L"Ħassar", L"Informazzjoni", L"Settings", L"Dwar", L"Aġġorna", L"↑ Fuq", L"Iffiltra...",
          L"Isem", L"Daqs", L"Kompressat", L"Proporzjon", L"Tip", L"Modifikat", L"Fowlder prinċipali", L"Fowlder", L"Fajl",
          L"Iftaħ b'WinZ", L"Estraġġi hawn", L"Estraġġi fil-fowlder\\", L"Estraġġi fajls...", L"Ittestja arkivju", L"Żid fl-arkivju...", L"Kompressa f'.7z", L"Kompressa f'.zip",
          L"Fittex...", L"OK", L"Ikkanċella", L"Agħlaq", L"Waqqaf", L"Kompli", L"Sfond", L"Veloċità:", L"Fadal:",
          L"Installazzjoni WinZ v5.1.0", L"Installa", L"Neħħi WinZ v5.1.0", L"Neħħi", L"Settings WinZ", L"Applika && Ikoni", L"Dwar WinZ & Aġġornament", L"Iċċekkja", L"Niżżel && Installa" },

        // 69. Irish (Ireland)
        { L"ga", L"Gaeilge — Irish (Ireland)",
          L"WinZ — Bainisteoir Cartlainne", L"Oscail", L"Cuir leis", L"Bain amach", L"Tástáil", L"Scrios", L"Eolas", L"Socruithe", L"Maidir le", L"Nuashonraigh", L"↑ Suas", L"Scag...",
          L"Ainm", L"Méid", L"Comhbhrúite", L"Cóimheas", L"Cineál", L"Athraithe", L"Máthairfhillteán", L"Fillteán", L"Comhad",
          L"Oscail le WinZ", L"Bain amach anseo", L"Bain amach go fillteán\\", L"Bain comhaid amach...", L"Tástáil cartlann", L"Cuir le cartlann...", L"Comhbhrúigh go .7z", L"Comhbhrúigh go .zip",
          L"Brabhsáil...", L"Ceart go leor", L"Cealaigh", L"Dún", L"Cuir ar sos", L"Lean ar aghaidh", L"Cúlra", L"Luas:", L"Fágtha:",
          L"Suiteáil WinZ v5.1.0", L"Suiteáil", L"Díshuiteáil WinZ v5.1.0", L"Díshuiteáil", L"Socruithe WinZ", L"Cuir i bhfeidhm && Deilbhíní", L"Maidir le WinZ & Nuashonrú", L"Seiceáil", L"Íoslódáil && Suiteáil" },

        // 70. Luxembourgish (Luxembourg)
        { L"lb", L"Lëtzebuergesch — Luxembourgish (Luxembourg)",
          L"WinZ — Archivmanager", L"Opmaachen", L"Derbäisetzen", L"Auspacken", L"Testen", L"Läschen", L"Info", L"Astellungen", L"Iwwer", L"Update", L"↑ Eroop", L"Filteren...",
          L"Numm", L"Gréisst", L"Gepackt", L"Verhältnis", L"Typ", L"Geännert", L"Iwwergeuerdnet Dossier", L"Dossier", L"Datei",
          L"Mat WinZ opmaachen", L"Hei auspacken", L"An Dossier auspacken\\", L"Dateien auspacken...", L"Archiv testen", L"An Archiv derbäisetzen...", L"Als .7z packen", L"Als .zip packen",
          L"Duerchsichen...", L"OK", L"Ofbriechen", L"Zoumaachen", L"Paus", L"Weiderfueren", L"Hannergrond", L"Vitesse:", L"Iwwreg:",
          L"WinZ v5.1.0 Installatioun", L"Installéieren", L"WinZ v5.1.0 Deinstalléieren", L"Deinstalléieren", L"WinZ Astellungen", L"Uwenden && Symboler", L"Iwwer WinZ & Update", L"Préiwen", L"Eroflueden && Installéieren" },

        // 71. Catalan (Andorra / Spain)
        { L"ca", L"Català — Catalan (Andorra)",
          L"WinZ — Gestor d'arxius", L"Obre", L"Afegeix", L"Extreu", L"Prova", L"Suprimeix", L"Info", L"Configuració", L"Quant a", L"Actualitza", L"↑ Amunt", L"Filtra...",
          L"Nom", L"Mida", L"Comprimit", L"Relació", L"Tipus", L"Modificat", L"Carpeta superior", L"Carpeta", L"Fitxer",
          L"Obre amb WinZ", L"Extreu aquí", L"Extreu a carpeta\\", L"Extreu fitxers...", L"Prova arxiu", L"Afegeix a l'arxiu...", L"Comprimeix en .7z", L"Comprimeix en .zip",
          L"Navega...", L"D'acord", L"Cancel·la", L"Tanca", L"Pausa", L"Reprèn", L"Segon pla", L"Velocitat:", L"Restant:",
          L"Instal·lació WinZ v5.1.0", L"Instal·la", L"Desinstal·la WinZ v5.1.0", L"Desinstal·la", L"Configuració WinZ", L"Aplica && Icones", L"Quant a WinZ & Actualització", L"Comprova", L"Baixa && Instal·la" },

        // 72. Haitian Creole (Haiti)
        { L"ht", L"Kreyòl Ayisyen — Haitian Creole (Haiti)",
          L"WinZ — Jesyonè Achiv", L"Ouvri", L"Ajoute", L"Ekstrè", L"Teste", L"Efase", L"Enfo", L"Paramèt", L"Sou", L"Mizajou", L"↑ Anwo", L"Filtre...",
          L"Non", L"Gwosè", L"Konprese", L"Rapò", L"Kalite", L"Modifye", L"Dosye paran", L"Dosye", L"Fichye",
          L"Ouvri ak WinZ", L"Ekstrè isit la", L"Ekstrè nan dosye\\", L"Ekstrè fichye...", L"Teste achiv", L"Ajoute nan achiv...", L"Konprese an .7z", L"Konprese an .zip",
          L"Chèche...", L"OK", L"Anile", L"Fèmen", L"Poz", L"Kontinye", L"An background", L"Vitès:", L"Rete:",
          L"Enstalasyon WinZ v5.1.0", L"Enstale", L"Dezenstale WinZ v5.1.0", L"Dezenstale", L"Paramèt WinZ", L"Aplike && Ikòn", L"Sou WinZ & Mizajou", L"Verifye", L"Telechaje && Enstale" },
    };
    return packs;
}

inline const std::vector<LangInfo>& GetSupportedLanguages() {
    static std::vector<LangInfo> list;
    if (list.empty()) {
        for (const auto& p : GetAllLangPacks()) list.push_back({ p.code, p.display });
    }
    return list;
}

inline std::wstring Utf8ToWide(const std::string& s) {
    if (s.empty()) return {};
    int len = MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), nullptr, 0);
    std::wstring out(len, L'\0');
    MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), out.data(), len);
    return out;
}

inline std::string WideToUtf8(const std::wstring& s) {
    if (s.empty()) return {};
    int len = WideCharToMultiByte(CP_UTF8, 0, s.data(), (int)s.size(), nullptr, 0, nullptr, nullptr);
    std::string out(len, '\0');
    WideCharToMultiByte(CP_UTF8, 0, s.data(), (int)s.size(), out.data(), len, nullptr, nullptr);
    return out;
}

inline std::wstring Tr(const std::wstring& lang, const char* key) {
    std::wstring l = lang;
    std::transform(l.begin(), l.end(), l.begin(), ::towlower);
    std::string k(key);

    // Extended prose strings (English + Vietnamese full, English fallback for others)
    if (l == L"vi") {
        if (k == "setup_sub")        return L"C++ Win32 siêu nhẹ • Lõi libarchive • 60 Biểu tượng • 72 Ngôn ngữ";
        if (k == "setup_lang")       return L"Ngôn ngữ cài đặt & ứng dụng:";
        if (k == "setup_dir")        return L"Thư mục cài đặt:";
        if (k == "setup_opt_icons")  return L"Đặt lại 60 biểu tượng tệp nén && ảnh đĩa (.zip, .rar, .7z, .iso...)";
        if (k == "setup_opt_menu")   return L"Thêm trình đơn chuột phải hợp nhất 'WinZ ►' (0ms)";
        if (k == "setup_opt_win11")  return L"Windows 11: Hiển thị trực tiếp trình đơn đầy đủ khi nhấp phải";
        if (k == "setup_opt_short")  return L"Tạo lối tắt trên Màn hình chính và Trình đơn Bắt đầu";
        if (k == "setup_opt_launch") return L"Mở WinZ ngay sau khi cài đặt hoàn tất";
        if (k == "setup_done_in")    return L"Cài đặt WinZ v5.1.0 thành công!";
        if (k == "uninst_sub")       return L"Gỡ bỏ hoàn toàn WinZ, liên kết tệp nén và trình đơn chuột phải";
        if (k == "uninst_desc")      return L"Nhấn 'Gỡ cài đặt' để xóa sạch WinZ và khôi phục biểu tượng mặc định.";
        if (k == "uninst_done")      return L"Đã gỡ cài đặt WinZ hoàn toàn!";
        if (k == "set_unreg")        return L"Gỡ liên kết";
        if (k == "set_restart_exp")  return L"Khởi động lại Explorer (Win 11)";
        if (k == "msg_applied")      return L"Đã lưu cài đặt, cập nhật chuột phải và đặt lại 60 biểu tượng!";
        if (k == "about_desc")       return L"Trình quản lý tệp nén C++ Win32 siêu nhẹ sử dụng lõi mã nguồn mở libarchive.";
        if (k == "about_website")    return L"Trang web:";
        if (k == "about_email")      return L"Email:";
        if (k == "about_github")     return L"Mã nguồn:";
        if (k == "about_os_hdr")     return L"Mã nguồn mở & Công nghệ đã dùng";
        if (k == "about_os_body")    return L"• Lõi libarchive 3.7.7 (BSD-2-Clause) + zlib + liblzma (xz) + zstd\r\n• Win32 API, Common Controls v6, WinHTTP & CNG/bcrypt — Microsoft\r\n• Giao diện WinZ & 60 biểu tượng định dạng — phuonglam505";
        if (k == "about_upd_hdr")    return L"Cập nhật phần mềm";
        if (k == "about_checking")   return L"Đang kiểm tra phiên bản mới trên GitHub...";
        if (k == "about_uptodate")   return L"Bạn đang sử dụng phiên bản mới nhất (v5.1.0).";
        if (k == "about_new_ver")    return L"Đã có phiên bản mới: ";
        if (k == "about_check_err")  return L"Không thể kết nối GitHub để kiểm tra cập nhật.";
        if (k == "about_downloading")return L"Đang tải bản cập nhật...";
        if (k == "about_dl_err")     return L"Tải thất bại. Đang mở trang GitHub...";
        if (k == "del_confirm")      return L"Xác nhận xóa các mục đã chọn?";
    }

    // Lookup in 72-language table
    const auto& packs = GetAllLangPacks();
    const LangPack* p = &packs[0];
    for (const auto& item : packs) {
        std::wstring code = item.code;
        std::transform(code.begin(), code.end(), code.begin(), ::towlower);
        if (code == l) { p = &item; break; }
    }

    if (k == "app_title")          return p->app_title;
    if (k == "btn_open")           return p->btn_open;
    if (k == "tb_add")             return p->tb_add;
    if (k == "tb_extract")         return p->tb_extract;
    if (k == "tb_test")            return p->tb_test;
    if (k == "tb_delete")          return p->tb_delete;
    if (k == "tb_info")            return p->tb_info;
    if (k == "tb_settings")        return p->tb_settings;
    if (k == "tb_about")           return p->tb_about;
    if (k == "tb_update")          return p->tb_update;
    if (k == "btn_up")             return p->btn_up;
    if (k == "filter_cue")         return p->filter_cue;
    if (k == "col_name")           return p->col_name;
    if (k == "col_size")           return p->col_size;
    if (k == "col_packed")         return p->col_packed;
    if (k == "col_ratio")          return p->col_ratio;
    if (k == "col_type")           return p->col_type;
    if (k == "col_modified")       return p->col_modified;
    if (k == "parent_folder")      return p->parent_folder;
    if (k == "folder")             return p->folder;
    if (k == "file")               return p->file;
    if (k == "ctx_open")           return p->ctx_open;
    if (k == "ctx_extract_here")   return p->ctx_extract_here;
    if (k == "ctx_extract_dir")    return p->ctx_extract_dir;
    if (k == "ctx_extract")        return p->ctx_extract;
    if (k == "ctx_test")           return p->ctx_test;
    if (k == "ctx_add")            return p->ctx_add;
    if (k == "ctx_quick_7z")       return p->ctx_quick_7z;
    if (k == "ctx_quick_zip")      return p->ctx_quick_zip;
    if (k == "btn_browse")         return p->btn_browse;
    if (k == "btn_ok")             return p->btn_ok;
    if (k == "btn_cancel")         return p->btn_cancel;
    if (k == "btn_close")          return p->btn_close;
    if (k == "btn_pause")          return p->btn_pause;
    if (k == "btn_resume")         return p->btn_resume;
    if (k == "btn_bg")             return p->btn_bg;
    if (k == "lbl_speed")          return p->lbl_speed;
    if (k == "lbl_eta")            return p->lbl_eta;
    if (k == "setup_title")        return p->setup_title;
    if (k == "setup_btn_in")       return p->setup_btn_in;
    if (k == "uninst_title")       return p->uninst_title;
    if (k == "uninst_btn")         return p->uninst_btn;
    if (k == "set_title")          return p->set_title;
    if (k == "set_apply")          return p->set_apply;
    if (k == "about_title")        return p->about_title;
    if (k == "about_btn_check")    return p->about_btn_check;
    if (k == "about_btn_download") return p->about_btn_download;

    // English fallback for extended prose strings
    if (k == "setup_sub")        return L"Ultra-light Pure C++ Win32 • libarchive Core • 60 Icons • 72 Languages";
    if (k == "setup_lang")       return L"Setup & App Language:";
    if (k == "setup_dir")        return L"Destination folder:";
    if (k == "setup_opt_icons")  return L"Reset 60 archive && disk image icons (.zip, .rar, .7z, .iso, .wim...)";
    if (k == "setup_opt_menu")   return L"Add unified 'WinZ ►' context menu (Extract && Compress, 0ms)";
    if (k == "setup_opt_win11")  return L"Windows 11: Show full classic context menu directly on right-click";
    if (k == "setup_opt_short")  return L"Create Desktop and Start Menu shortcuts";
    if (k == "setup_opt_launch") return L"Launch WinZ after installation completes";
    if (k == "setup_done_in")    return L"WinZ v5.1.0 has been installed successfully!";
    if (k == "uninst_sub")       return L"Completely remove WinZ, file associations, and context menus";
    if (k == "uninst_desc")      return L"Click 'Uninstall' to cleanly remove WinZ and restore default Windows icons.";
    if (k == "uninst_done")      return L"WinZ has been completely uninstalled!";
    if (k == "set_unreg")        return L"Unregister All";
    if (k == "set_restart_exp")  return L"Restart Explorer (Win 11 Menu)";
    if (k == "msg_applied")      return L"Settings saved, context menu updated, and 60 icons refreshed!";
    if (k == "about_desc")       return L"Ultra-lightweight Pure C++ Win32 archive manager powered by libarchive.";
    if (k == "about_website")    return L"Website:";
    if (k == "about_email")      return L"Email:";
    if (k == "about_github")     return L"Source Code:";
    if (k == "about_os_hdr")     return L"Open-Source Libraries & Credits";
    if (k == "about_os_body")    return L"• libarchive 3.7.7 (BSD-2-Clause) + zlib + liblzma (xz) + zstd\r\n• Win32 API, Common Controls v6, WinHTTP & CNG/bcrypt — Microsoft\r\n• WinZ Native Archiver & 60 Custom Icons — phuonglam505";
    if (k == "about_upd_hdr")    return L"Software Update";
    if (k == "about_checking")   return L"Checking GitHub for updates...";
    if (k == "about_uptodate")   return L"You are using the latest version (v5.1.0).";
    if (k == "about_new_ver")    return L"New version available: ";
    if (k == "about_check_err")  return L"Could not connect to GitHub to check for updates.";
    if (k == "about_downloading")return L"Downloading update...";
    if (k == "about_dl_err")     return L"Download failed. Opening GitHub release page...";
    if (k == "del_confirm")      return L"Move selected item(s) to Recycle Bin / Delete from archive?";
    return L"";
}

} // namespace winz
