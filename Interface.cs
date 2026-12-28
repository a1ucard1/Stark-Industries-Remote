using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Setup : Form {
    readonly KeyButton[] languages = new KeyButton[3];
    readonly Label[] rows = new Label[3], details = new Label[3];
    readonly Timer spinner = new Timer { Interval = 60 };
    KeyButton theme, test, install, close, more;
    Label version, title, description, notice, server;
    bool busy, finished, blocked, testing, serverOk;
    int stage = -1, spinAngle;
    Exception failure;
    bool HasError { get { return failure != null; } }

    // Resolve the release, prepare the package and verify its signature in the same row.
    int CurrentRow {
        get { return stage < 1 ? 0 : stage < 4 ? 1 : stage < 6 ? 2 : 3; }
    }

    bool IsActiveRow(int index) {
        return testing ? index==0 : stage>=0 && index==CurrentRow;
    }
    bool IsCompleteRow(int index) {
        return !testing && (stage>=0 ? index<CurrentRow : index==0 && serverOk);
    }

    static float DisplayScale() {
        var work = Screen.PrimaryScreen.WorkingArea;
        using (var desktop = Graphics.FromHwnd(IntPtr.Zero)) {
            float factor = desktop.DpiX / 96f;
            float limit = Math.Min((work.Width-24f)/CanvasWidth, (work.Height-64f)/CanvasHeight);
            return Math.Max(.75f, Math.Min(factor,limit));
        }
    }

    readonly bool legacyLayout;
    public Setup() : this(DisplayScale()) {}
    internal Setup(float scale) : this(scale,LegacyWindows,UseX86) {}
    internal Setup(float scale,bool legacy,bool x86) {
        legacyLayout=legacy;
        zoom = scale;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(Px(CanvasWidth),Px(CanvasHeight));
        BackColor = Paper;
        Icon = new Icon(Resource("Stark.ico"),64,64);
        CacheSidebar();

        AccessibleDescription = "Stark Remote · Stark Industries";
        server = LabelAt(30,410,240,22,14,Sky,true);
        LabelAt(29,432,246,36,22,Color.White,true).Text = Host;
        LabelAt(54,472,212,25,15,C("C4D5E4")).Text = "WSS   ·   TCP 443";
        test = ButtonAt("test",Kind.Probe,30,518,238,51,15);
        test.Click += TestConnection;

        version = LabelAt(358,27,194,26,16,Quiet);
        version.Text = "Windows "+(x86 ? "x86" : "x64")+"   /   v2.2.2";
        theme = ButtonAt("theme",Kind.Theme,557,18,114,40,14);
        theme.Click += (s,e) => { dark = !dark; Render(); };
        for(int i=0;i<languages.Length;i++) {
            int index=i;
            var b=languages[i]=ButtonAt("lang"+i,Kind.Language,694+i*49,18,44,40,14);
            b.Text=new[]{"EN","DE","RU"}[i];
            b.AccessibleName=new[]{"English","Deutsch","Русский"}[i];
            b.Click += (s,e) => { lang=index; Render(); };
        }

        title = LabelAt(337,84,500,49,29,Ink,true);
        ((CopyLabel)title).heading = true;
        description = LabelAt(335,137,506,55,17,Body);
        for(int i=0;i<3;i++) {
            rows[i]=LabelAt(389,StepY-24+StepGap*i,451,25,17,Ink,true);
            details[i]=LabelAt(389,StepY+StepGap*i,451,39,16,Body);
        }
        notice=LabelAt(364,442,476,57,16,Body);
        close=ButtonAt("close",Kind.Close,324,512,106,52,15);
        close.Click += (s,e) => Close();
        more=ButtonAt("more",Kind.More,434,512,101,52,14);
        more.Click += (s,e) => {
            if (failure != null) MessageBox.Show(this,failure.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Information);
        };
        install=ButtonAt("install",Kind.Main,544,512,293,52,15);
        install.Click += StartSetup;
        theme.TabIndex=0;
        for(int i=0;i<3;i++) languages[i].TabIndex=i+1;
        test.TabIndex=4;install.TabIndex=5;more.TabIndex=6;close.TabIndex=7;
        FormClosing += (s,e) => {
            if (busy && e.CloseReason==CloseReason.UserClosing) e.Cancel=true;
        };
        spinner.Tick += (s,e) => {
            spinAngle=(spinAngle+20)%360;
            Invalidate(BoundsAt(330,StepY-22+StepGap*(testing?0:CurrentRow),46,44));
        };
        string locale=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        lang=locale=="de" ? 1 : locale=="ru" ? 2 : 0;
        Render();
    }

    void Render() {
        BackColor=Paper;
        title.ForeColor=Ink;
        version.ForeColor=Quiet;
        description.ForeColor=Body;
        theme.Text=dark?T("Light","Hell","Светлая"):T("Dark","Dunkel","Тёмная");
        theme.AccessibleName=dark ? T("Use light mode","Hellen Modus verwenden","Включить светлую тему")
                                  : T("Use dark mode","Dunklen Modus verwenden","Включить тёмную тему");
        tips.SetToolTip(theme,theme.AccessibleName);
        for(int i=0;i<languages.Length;i++) {
            languages[i].selected=i==lang;
            languages[i].Enabled=!busy && !finished;
            languages[i].AccessibleDescription=i==lang?T("Selected","Ausgewählt","Выбрано"):"";
        }
        Text=T("Stark Remote Setup","Stark Remote installieren","Установка Stark Remote");
        server.ForeColor=serverOk ? C("6EE4BC") : Sky;
        server.Text=serverOk ? T("WSS VERIFIED","WSS GEPRÜFT","WSS ПРОВЕРЕН")
                             : T("SERVER","SERVER","СЕРВЕР");
        test.Enabled=!busy && !finished && !blocked;
        test.Text=testing?T("Testing…","Test läuft…","Проверка…")
                       :serverOk?T("Test again","Erneut testen","Проверить ещё раз")
                       :T("Test connection","Verbindung testen","Проверить связь");
        tips.SetToolTip(test,T("Test WSS without installing anything","WSS ohne Installation testen","Проверить WSS без установки"));
        SetMessages();
        title.Text=title.Text.ToUpperInvariant();
        title.Font=display.At(((HasError || finished) && title.Text.Length>24 ? 26 : 29)*zoom);
        SetRows();
        close.Text=T("Close","Schließen","Закрыть");
        close.Enabled=!busy;
        close.Visible=!finished&&!blocked;
        more.Visible=HasError;
        more.Text=T("Details","Details","Подробно");
        more.Left=Px(blocked ? 324 : 434);
        install.Enabled=!busy;
        install.forward=!busy&&!blocked&&!finished;
        install.Text=finished||blocked ? close.Text :
                     busy ? T("Please wait…","Bitte warten…","Подождите…") :
                     HasError ? T("Retry","Erneut versuchen","Повторить") :
                     T("Check and install","Prüfen und installieren","Проверить и установить");
        if (testing) install.Text=T("Testing only…","Nur Verbindungstest…","Только проверка…");
        CancelButton=busy?null:finished||blocked?install:close;
        spinner.Enabled=busy;
        Invalidate(true);Update();
    }

    void SetMessages() {
        title.Text=T("Install Stark Remote","Stark Remote installieren","Установка Stark Remote");
        description.Text=T("Set up RustDesk for remote access on this PC.\nNo permanent password will be set.",
            "RustDesk richtet den Fernzugriff auf diesem PC ein.\nEs wird kein dauerhaftes Passwort festgelegt.",
            "Установите RustDesk для удалённого доступа к этому компьютеру без постоянного пароля.");
        notice.ForeColor=Body;
        notice.Text=T("Setup uses IPv6 and GitHub.",
            "Es wird auf IPV6 & GitHub zugegriffen.",
            "Для установки используются IPv6 и GitHub.");
        if(legacyLayout) notice.Text=T("Legacy setup uses the bundled 32-bit client. IPv6 and updated Windows certificates are required.",
            "Für den 32-Bit-Client werden IPv6 und aktuelle Windows-Zertifikate benötigt.",
            "Для встроенного 32-битного клиента нужны IPv6 и актуальные сертификаты Windows.");
        if(HasError && !testing) {
            ShowFailure();
        } else if (finished) {
            title.Text=T("Setup complete","Installation abgeschlossen","Установка завершена");
            description.Text=T("Open Stark Remote on your desktop and check that RustDesk shows Ready.",
                "Öffnen Sie Stark Remote auf dem Desktop und prüfen Sie, ob RustDesk „Bereit“ anzeigt.",
                "Откройте Stark Remote на рабочем столе и проверьте статус готовности RustDesk.");
            notice.Text=T("Server settings verified.","Servereinstellungen geprüft.","Настройки сервера проверены.");
        } else if (testing) {
            title.Text=T("Testing connection","Verbindungstest","Проверка связи");
            description.Text=T("Checking the ID and relay servers over WSS. This test does not install software.",
                "ID- und Relay-Server werden über WSS getestet. Es wird nichts installiert.",
                "Проверка обоих серверов через WSS без установки программ.");
        } else if (busy) {
            title.Text=stage<4?T("Checking setup","Vorbereitung läuft","Подготовка к установке"):
                                T("Installing Stark Remote","Installation läuft","Идёт установка");
            notice.Text=T("Step ","Schritt ","Шаг ")+(CurrentRow+1)+T(" of 3"," von 3"," из 3")+"   ·   "+
                T("Keep this window open.","Bitte lassen Sie das Fenster geöffnet.","Не закрывайте это окно.");
        } else if (serverOk) {
            notice.ForeColor=Success;
            notice.Text=T("Both WSS connections passed. No software was installed.",
                "Beide WSS-Verbindungen funktionieren. Es wurde nichts installiert.",
                "Оба соединения WSS проверены. Ничего не установлено.");
        }
    }

    void ShowFailure() {
        notice.ForeColor=Alert;
        title.Text=T("Setup stopped","Installation gestoppt","Установка остановлена");
        if(failure is PlatformNotSupportedException) {
            description.Text=failure.Message;
            notice.Text=T("Windows update required.","Windows-Update erforderlich.","Обновите Windows.");
        } else if(failure is ExistingClientException) {
            title.Text=T("Already installed","RustDesk erkannt","Уже установлено");
            description.Text=T("RustDesk or Stark Remote is already on this computer.",
                "Die Installation wurde gestoppt, damit bestehende Verbindungen nicht unterbrochen werden.",
                "На этом компьютере уже есть RustDesk или Stark Remote.");
            notice.Text=T("Setup left your existing installation untouched.",
                "RustDesk oder Stark Remote wurde erkannt. Es wurde nichts geändert.","Текущая установка не изменена.");
        } else if(stage==0) {
            title.Text=T("Connection failed","Verbindung fehlgeschlagen","Ошибка подключения");
            description.Text=T("The server did not accept both secure WebSocket connections. Nothing was installed.",
                "Die beiden WSS-Verbindungen konnten nicht bestätigt werden. Es wurde nichts installiert.",
                "Проверка защищённых соединений с сервером не пройдена. Ничего не установлено.");
            notice.Text=T("Check IPv6, DNS and the server certificate. Then retry.",
                "Prüfen Sie IPv6, DNS und das Serverzertifikat und versuchen Sie es erneut.",
                "Проверьте IPv6, DNS и сертификат сервера, затем повторите попытку.");
        } else if(stage>0&&stage<4) {
            description.Text=stage==3?T("The package did not pass the signature or checksum check.",
                "Die Signatur oder Prüfsumme des Pakets konnte nicht bestätigt werden.",
                "Не удалось подтвердить подпись или контрольную сумму пакета."):
                legacyLayout ? T("The bundled package could not be prepared.","Das integrierte Paket konnte nicht vorbereitet werden.","Не удалось подготовить встроенный пакет.") :
                T("Setup could not get a verified RustDesk package from GitHub.",
                "Das geprüfte RustDesk-Paket von GitHub ist nicht verfügbar.",
                "Не удалось получить проверенный пакет RustDesk с GitHub.");
            notice.Text=T("Nothing was installed. See Details before retrying.",
                "Es wurde nichts installiert. Prüfen Sie vor dem nächsten Versuch die Details.",
                "Ничего не установлено. Перед повтором откройте подробности.");
        } else {
            description.Text=stage<0 ? T("Could not check for an existing installation.",
                "Vorhandene Installationen konnten nicht geprüft werden.","Не удалось проверить наличие RustDesk.") :
                T("Setup could not finish. RustDesk may already be installed.",
                "Die Einrichtung ist unvollständig. RustDesk ist möglicherweise bereits installiert.",
                "Установка не завершена. Возможно, RustDesk уже установлен.");
            notice.Text=T("Open Details and check RustDesk before use.",
                "Öffnen Sie die Details und prüfen Sie RustDesk vor der Nutzung.",
                "Откройте подробности и проверьте RustDesk перед использованием.");
        }
    }

    void SetRows() {
        string[] labels={
          T("Check connection","Verbindung prüfen","Проверка соединения"),
          T("Verify RustDesk","RustDesk prüfen","Проверка RustDesk"),
          T("Install and configure","Installieren und einrichten","Установка и настройка")
        };
        string[] normal={
          T("Test the ID and relay servers over WSS","ID- und Relay-Server über WSS testen","Проверить серверы ID и ретрансляции через WSS"),
          T("Check the latest stable version and its signature","Aktuelle stabile Version und Signatur prüfen","Проверить стабильную версию и её подпись"),
          T("Save the server settings and add a desktop shortcut","Server und Desktopverknüpfung einrichten","Настроить сервер и создать ярлык на рабочем столе")
        };
        string[] done={
          T("Both secure connections verified","Beide WSS-Verbindungen bestätigt","Оба соединения WSS проверены"),
          T("Checksum and publisher signature verified","Prüfsumme und Signatur bestätigt","Подпись и контрольная сумма проверены"),
          T("Server configured and desktop shortcut created","Server eingerichtet und Verknüpfung erstellt","Сервер настроен, ярлык создан")
        };
        string[] current={
          T("Testing WSS…","WSS wird geprüft…","Проверка WSS…"),
          T("Looking up the release on GitHub…","Versionsabfrage bei GitHub…","Поиск версии на GitHub…"),
          T("Preparing the installation package…","Installationspaket wird vorbereitet…","Подготовка пакета…"),
          T("Verifying signature and checksum…","Signatur und Prüfsumme werden geprüft…","Проверка подписи и контрольной суммы…"),
          T("Installing the Windows service…","Windows-Dienst wird installiert…","Установка службы Windows…"),
          T("Checking settings and adding shortcut…","Einstellungen prüfen und Verknüpfung anlegen…","Проверка настроек и создание ярлыка…")
        };
        if(legacyLayout) {
            normal[1]=T("Check bundled RustDesk 1.5.5 (32-bit)","RustDesk 1.5.5 (32 Bit) aus dem Paket prüfen","Проверить встроенный RustDesk 1.5.5 (32 бита)");
            current[1]=T("Selecting the legacy client…","32-Bit-Version wird ausgewählt…","Выбор 32-битной версии…");
        }
        for(int i=0;i<3;i++) {
            rows[i].ForeColor=Ink;
            rows[i].Text=labels[i];
            bool active=IsActiveRow(i);
            details[i].ForeColor=active?(HasError&&!testing?Alert:Accent):Body;
            details[i].Text=IsCompleteRow(i)?done[i]:!active?normal[i]:HasError&&!testing?
                T("Step incomplete","Schritt nicht abgeschlossen","Шаг не завершён"):current[testing?0:stage];
        }
    }

    // The test button only opens TLS connections. No MSI, service or client calls.
    async void TestConnection(object sender, EventArgs args) {
        if(busy)return;
        testing=busy=true;
        serverOk=false;
        Render();
        try {
            await Probe();
            serverOk=true;
            if(stage==0&&HasError) { stage=-1;failure=null; }
        } catch(Exception ex) {
            MessageBox.Show(this,ex.Message,T("Connection test","Verbindungstest","Проверка связи"),
                MessageBoxButtons.OK,MessageBoxIcon.Warning);
        } finally {
            busy=testing=false;
            Render();
        }
    }

    void Step(int n) { stage=n;Render(); }

    async void StartSetup(object sender,EventArgs args) {
        if(busy)return;
        if(finished||blocked) { Close(); return; }
        busy=true;failure=null;serverOk=false;
        try {
            stage=-1;
            Fresh();
            Step(0);
            await Probe();
            serverOk=true;
            Step(1);
            var release=await Task.Run(()=>Latest());
            Step(2);
            await Task.Run(()=>Install(release,n=>Invoke(new Action(()=>Step(n)))));
            finished=true;stage=6;
        } catch(Exception ex) {
            blocked=stage<0||stage>=4||ex is ExistingClientException;
            failure=ex;
        } finally {
            busy=false;Render();
        }
    }

    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Application.Run(new Setup());
    }
}
