using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
using System.Net;

class Window : Form {
    State s=State.Load();
    Form hud=new Form();
    Label status=new Label(), mini=new Label(), heading=new Label();
    ProgressBar mainProgress,overlayProgress;
    Label[] mainMetrics, hudMetrics;
    Button pin, hudSettings, join;
    Server selected;
    string selectedPlace;
    Button go, next, stop, halt, options;
    CancellationTokenSource work;
    readonly Queue<string> recent=new Queue<string>();
    NotifyIcon tray;
    bool quitting;
    static readonly Dictionary<string,string> english=new Dictionary<string,string>{
        {"Проверяем доступность сервера…","Checking server availability…"},{"Не удалось проверить сервер. Повторите поиск.","Could not check the server. Try searching again."},{"Сервер исчез или заполнен. Нажмите поиск ещё раз.","Server unavailable or full. Search again."},{"Открыть","Open"},{"Игроки · список Roblox","Players · Roblox list"},{"Данные сервера","Server data"},{"При поиске","At search"},{"Нет свежих данных","No recent data"},{"Ограничить число игроков","Limit player count"},{"Сначала меньше игроков, затем ниже пинг.","Fewest players first, then lowest ping."},{"Плавность интерфейса","Interface motion"},{"Попробовать","Preview"},{"Готово ✓","Done ✓"},
        {"Панель","Overlay"},
        {"Выход","Quit"},
        {"Настройки","Settings"},
        {"Найти свободный сервер","Find a quiet server"},
        {"Остановить поиск","Stop search"},
        {"Поверх ✓","Pinned ✓"},
        {"Поверх","Pin"},
        {"Скрыть панель","Hide overlay"},
        {"Перейти на найденный сервер","Join selected server"},
        {"Готово к поиску","Ready to search"},
        {"Горячая клавиша занята. Выберите другую.","Shortcut in use. Choose another."},
        {"Игроки","Players"},
        {"Пинг Roblox","Roblox ping"},
        {"Проверено","Checked"},
        {"Лучший результат","Best result"},
        {" мс"," ms"},
        {" игр. · "," players · "},
        {"Готово","Ready"},
        {"Сравниваем публичные серверы…","Comparing public servers…"},
        {"Поиск","Searching"},
        {"Нет серверов с известным пингом. Попробуйте другой режим.","No servers with ping data. Try another mode."},
        {"Подходящих серверов нет.","No matching servers."},
        {"Нет результата","No match"},
        {"Сервер найден · ","Server found · "},
        {"Сервер найден","Server found"},
        {"Поиск остановлен","Search stopped"},
        {"Время ожидания истекло. Повторите поиск.","Request timed out. Try again."},
        {"Roblox ограничил запросы. Попробуйте через минуту.","Roblox rate limit. Try again in a minute."},
        {"Ошибка","Error"},
        {"Ошибка сети","Network error"},
        {"Ошибка списка серверов","Server list error"},
        {"Открываем Roblox…","Opening Roblox…"},
        {"Подключение","Joining"},
        {"Запрошен переход · игроков ","Join requested · players "},
        {" из "," of "},
        {"Переход передан","Join requested"},
        {"Не удалось открыть Roblox.","Could not open Roblox."},
        {"Поиск серверов","Server search"},
        {"Оформление и панель","Appearance and overlay"},
        {"Приоритет поиска","Search priority"},
        {"Самые пустые","Fewest players"},
        {"Мин. пинг","Lowest ping"},
        {"Баланс","Balanced"},
        {"Максимум игроков","Player limit"},
        {"Глубина поиска","Search depth"},
        {"Быстрый","Quick"},
        {"Обычный","Normal"},
        {"Глубокий","Deep"},
        {"До 100 серверов · быстрый переход.","Up to 100 servers for a quick hop."},
        {"До 300 серверов · больше вариантов для сравнения.","Up to 300 servers to compare."},
        {"До 800 серверов · самый подробный поиск.","Up to 800 servers for a deeper search."},
        {"Place ID игры","Game place ID"},
        {"Тема","Theme"},
        {"Прозрачность","Transparency"},
        {"Клавиша панели","Overlay shortcut"},
        {"Сразу переходить","Join automatically"},
        {"Звук при переходе","Play sound on join"},
        {"Сохранить","Save"},
        {"Введите числовой Place ID.","Enter a numeric place ID."},
        {"Клавиша занята. Выберите другую.","Shortcut in use. Choose another."},
        {"По умолчанию","Reset defaults"},
        {"Не удалось сохранить настройки","Could not save settings"},
    };
    string T(string key){string value;return s.Language=="en" && english.TryGetValue(key,out value)?value:key;}
    void RefreshLanguage(Control parent){
        foreach(Control c in parent.Controls){
            if(c is Label || c is Button){
                foreach(var pair in english)if(c.Text==pair.Key || c.Text==pair.Value){c.Text=T(pair.Key);break;}
            }
            if(c.HasChildren)RefreshLanguage(c);
        }
    }
    void RestoreMain(){Show();WindowState=FormWindowState.Normal;Activate();}
    void ExitApp(){quitting=true;Close();}
    void TrayMenu(){
        var menu=new ContextMenuStrip();
        menu.Items.Add(T("Открыть"),null,(o,e)=>RestoreMain());
        menu.Items.Add(T("Панель"),null,(o,e)=>Toggle());
        menu.Items.Add(T("Выход"),null,(o,e)=>ExitApp());
        var old=tray.ContextMenuStrip;tray.ContextMenuStrip=menu;if(old!=null)old.Dispose();
    }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    public Window(){
        Font=new Font("Segoe UI",10); Text="Server Hopper"; ClientSize=new Size(405,212); FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize=new Size(440,254);
        heading.Text="Server Hopper"; heading.Font=new Font(Font.FontFamily,18,FontStyle.Bold);
        Put(this,heading,18,12,270,36);
        options=Btn(this,T("Настройки"),312,13,110,31,Settings);
        Put(this,status,20,53,402,30);
        mainMetrics=Metrics(this,20,91,400);
        go=Btn(this,T("Найти свободный сервер"),18,192,282,42,Search);
        stop=Btn(this,T("Остановить поиск"),18,192,282,42,Cancel);
        Btn(this,T("Панель"),309,192,113,42,Toggle);
        hud.Text="Server Hopper";hud.Icon=Icon;hud.TopMost=true;hud.ShowInTaskbar=false;
        hud.FormBorderStyle=FormBorderStyle.FixedToolWindow;hud.ClientSize=new Size(365,246);
        Put(hud,mini,12,10,144,42);
        hudSettings=Btn(hud,"⚙",160,10,44,30,Settings);hudSettings.AccessibleName=T("Настройки");
        pin=Btn(hud,T("Поверх ✓"),210,10,90,30,()=>{hud.TopMost=!hud.TopMost;pin.Text=hud.TopMost?T("Поверх ✓"):T("Поверх");});
        Btn(hud,"−",307,10,46,30,Toggle).AccessibleName=T("Скрыть панель");
        mainProgress=new ProgressBar{Minimum=0,Maximum=100};Put(this,mainProgress,18,183,404,3);
        overlayProgress=new ProgressBar{Minimum=0,Maximum=100};Put(hud,overlayProgress,12,150,341,3);
        hudMetrics=Metrics(hud,12,57,341);
        next=Btn(hud,T("Найти свободный сервер"),12,157,341,35,Search);
        halt=Btn(hud,T("Остановить поиск"),12,157,341,35,Cancel);
        join=Btn(hud,T("Перейти на найденный сервер"),12,199,341,33,JoinSelected);join.Enabled=false;
        hud.FormClosing+=(o,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;hud.Hide();}};
        hud.Move+=(o,e)=>{if(hud.Visible){s.X=hud.Left;s.Y=hud.Top;}};
        tray=new NotifyIcon{Icon=Icon,Text="Server Hopper",Visible=true};
        tray.MouseClick+=(o,e)=>{if(e.Button==MouseButtons.Left)RestoreMain();};
        TrayMenu();
        Shown+=(o,e)=>{Bind();if(Array.IndexOf(Environment.GetCommandLineArgs(),"--smoke-test")>=0) BeginInvoke(new Action(()=>{Toggle();Toggle();Close();RestoreMain();ExitApp();}));};
        FormClosing+=(o,e)=>{if(!quitting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}StopWatch();fade.Dispose();tray.Visible=false;tray.Dispose();Cancel();UnregisterHotKey(Handle,1);s.Save();};
        Apply();Say(T("Готово к поиску"));Busy(false);
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    bool editing;
    void Bind(){UnregisterHotKey(Handle,1);if(!RegisterHotKey(Handle,1,(uint)(s.Modifiers|0x4000),(uint)(s.KeyCode==0?(int)Keys.F1+s.Hotkey-1:s.KeyCode))) Say(T("Горячая клавиша занята. Выберите другую."));}
    protected override void WndProc(ref Message m){if(m.Msg==0x312) Toggle();base.WndProc(ref m);}
    void Toggle(){if(editing)return;if(hud.Visible){hud.Hide();return;} var a=Screen.FromControl(this).WorkingArea;
        hud.StartPosition=FormStartPosition.Manual;
        var p=new Point(s.X,s.Y);
        hud.Location=Screen.AllScreens.Any(sc=>sc.WorkingArea.Contains(new Rectangle(p,hud.Size)))?p:new Point(a.Right-hud.Width-16,a.Top+70);
        hud.Show();double target=s.Alpha/100.0;fade.Start(s.Motion,v=>hud.Opacity=target*(0.35+0.65*v));}
    readonly Transition fade=new Transition();
    static void Put(Control parent,Control c,int x,int y,int w,int h){c.SetBounds(x,y,w,h);parent.Controls.Add(c);}
    static Button Btn(Control parent,string label,int x,int y,int w,int h,Action action){
        var b=new SoftButton{Text=label,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand}; b.Click+=(o,e)=>action(); Put(parent,b,x,y,w,h);return b;}
    void PaintForm(Form f){
        f.Font=Font;f.BackColor=s.Theme==2?Color.WhiteSmoke:s.Theme==1?Color.FromArgb(20,20,22):Color.FromArgb(36,36,36);
        f.ForeColor=s.Theme==2?Color.FromArgb(35,39,43):Color.WhiteSmoke;
        StyleChildren(f,f);
        try{int dark=s.Theme==2?0:1;DwmSetWindowAttribute(f.Handle,20,ref dark,4);}catch(EntryPointNotFoundException){}}
    void StyleChildren(Form f,Control parent){foreach(Control c in parent.Controls){
            if(c is SoftButton)((SoftButton)c).Motion=s.Motion;
            if(c is SlideSwitch)((SlideSwitch)c).Motion=s.Motion;
            if(c is Panel)StyleChildren(f,c);
            c.ForeColor=Equals(c.Tag,"caption")?(s.Theme==2?Color.DimGray:Color.Silver):f.ForeColor;
            if(c is Button || c is TextBox || c is ComboBox || c is NumericUpDown)
                c.BackColor=s.Theme==2?Color.FromArgb(229,229,226):Color.FromArgb(54,54,55);
        }
    }
    void Apply(){PaintForm(this);PaintForm(hud);foreach(var b in new[]{go,next}){b.BackColor=s.Theme==2?Color.FromArgb(36,36,36):Color.FromArgb(163,210,187);b.ForeColor=s.Theme==2?Color.White:Color.FromArgb(32,32,32);}hud.Opacity=s.Alpha/100.0;}
    Label[] Metrics(Form f,int x,int y,int width){
        var values=new Label[4];
        var names=new[]{T("Игроки · список Roblox"),T("Пинг Roblox"),T("Проверено"),T("Данные сервера")};
        for(int i=0;i<4;i++){
            int left=x+(i%2)*width/2, top=y+(i/2)*44;
            Put(f,new Label{Text=names[i],Font=new Font(Font.FontFamily,9),Tag="caption"},left,top,width/2,18);
            values[i]=new Label{Text=i==2?"0":"—",Font=new Font(Font.FontFamily,11,FontStyle.Bold)};
            Put(f,values[i],left,top+18,width/2,24);
        }
        f.Paint+=(o,e)=>{using(var pen=new Pen(Color.FromArgb(65,f.ForeColor)))e.Graphics.DrawLine(pen,x,y-5,x+width,y-5);};
        return values;
    }
    void Progress(int count,Server best){
        mainProgress.Value=overlayProgress.Value=Math.Min(100,count/Math.Max(1,s.Pages));
        string delay=best==null || double.IsInfinity(best.Delay)?"—":best.Delay.ToString("0.#")+T(" мс");
        foreach(var values in new[]{mainMetrics,hudMetrics}){
            values[0].Text=best==null?"—":best.playing+" / "+best.maxPlayers;
            values[1].Text=delay;values[2].Text=count.ToString();
            values[3].Text=best==null?"—":T("При поиске");
        }
    }
    void Say(string msg,string shortText=null,bool error=false){
        status.Text=msg; mini.Text="● "+(shortText??T("Готово"));
        mini.ForeColor=error?(s.Theme==2?Color.DarkRed:Color.LightSalmon):(s.Theme==2?Color.DarkGreen:Color.FromArgb(139,206,176));
        mini.Refresh();
    }
    void Busy(bool busy){mainProgress.Visible=overlayProgress.Visible=busy;go.Visible=next.Visible=options.Enabled=hudSettings.Enabled=!busy;halt.Visible=stop.Visible=busy;}
    void Cancel(){if(work!=null)work.Cancel();}
    async void Search(){
        if(work!=null || checkingJoin)return;
        StopWatch();var c=new CancellationTokenSource();work=c;Busy(true);selected=null;join.Enabled=false;Progress(0,null);Say(T("Сравниваем публичные серверы…"),T("Поиск"));
        try{
            var excluded=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var id in recent)excluded.Add(id);
            string place=s.Place;
            var pick=await Servers.Find(place,s.Mode,s.Limit,s.Pages,excluded,c.Token,Progress);
            c.Token.ThrowIfCancellationRequested();
            if(pick==null && recent.Count>1){
                while(recent.Count>1)recent.Dequeue();
                pick=await Servers.Find(place,s.Mode,s.Limit,s.Pages,new HashSet<string>(recent,StringComparer.OrdinalIgnoreCase),c.Token,Progress);
                c.Token.ThrowIfCancellationRequested();
            }
            if(pick==null){Say(T("Подходящих серверов нет."),T("Нет результата"));return;}
            selected=pick;selectedAt=DateTime.UtcNow;selectedPlace=place;join.Enabled=true;
            Say(T("Сервер найден · ")+pick.playing+" / "+pick.maxPlayers,T("Сервер найден"));
            WatchSelected();if(s.AutoJoin)JoinSelected();else if(!hud.Visible)Toggle();
        }catch(OperationCanceledException){Say(c.IsCancellationRequested?T("Поиск остановлен"):T("Время ожидания истекло. Повторите поиск."));}
        catch(InvalidOperationException ex){Say(ex.Message=="rate"?T("Roblox ограничил запросы. Попробуйте через минуту."):ex.Message,T("Ошибка"),true);}
        catch(System.Net.Http.HttpRequestException ex){Say(T("Ошибка сети")+" · "+ex.GetBaseException().Message,T("Ошибка"),true);}
        catch(Exception ex){Say(T("Ошибка списка серверов")+" · "+ex.GetBaseException().Message,T("Ошибка"),true);}
        finally{work=null;c.Dispose();if(!IsDisposed)Busy(false);}
    }
    CancellationTokenSource watch;
    void StopWatch(){if(watch!=null)watch.Cancel();}
    async void WatchSelected(){
        StopWatch();
        var source=new CancellationTokenSource();watch=source;
        var target=selected;string place=selectedPlace;
        var tracker=new Servers.Tracker(place,target.id);
        DateTime lastSeen=DateTime.Now;
        int wait=8000;
        try{
            while(true){
                await System.Threading.Tasks.Task.Delay(wait,source.Token);
                if((!Visible || WindowState==FormWindowState.Minimized) && !hud.Visible)continue;
                Server current=null;
                string reason=s.Language=="ru"?"Вне страницы":"Not on page";
                wait=12000;
                try{current=await tracker.Read(2,source.Token);}
                catch(Servers.RateLimit ex){
                    reason=s.Language=="ru"?"Лимит Roblox":"Roblox limit";
                    wait=(int)Math.Min(int.MaxValue,Math.Max(15000,ex.Wait.TotalMilliseconds));
                }
                catch(System.Net.Http.HttpRequestException){reason=s.Language=="ru"?"Сеть":"Network";wait=20000;}
                catch(FormatException){reason=s.Language=="ru"?"Формат":"Format";wait=20000;}
                catch(OperationCanceledException){source.Token.ThrowIfCancellationRequested();reason=s.Language=="ru"?"Тайм-аут":"Timeout";}
                source.Token.ThrowIfCancellationRequested();
                if(current!=null)lastSeen=DateTime.Now;
                foreach(var values in new[]{mainMetrics,hudMetrics}){
                    if(current!=null){
                        values[0].Text=current.playing+" / "+current.maxPlayers;
                        values[1].Text=double.IsInfinity(current.Delay)?"—":current.Delay.ToString("0.#")+T(" мс");
                    }
                    values[3].Text=(current==null?reason+" · ":"")+lastSeen.ToString("HH:mm:ss");
                }
            }
        }catch(OperationCanceledException){}finally{if(watch==source)watch=null;source.Dispose();}
    }
    DateTime selectedAt;
    bool checkingJoin;
    async void JoinSelected(){
        if(selected==null || checkingJoin)return;
        var target=selected; var place=selectedPlace;
        checkingJoin=true;go.Enabled=next.Enabled=join.Enabled=false;
        try{
            Say(T("Проверяем доступность сервера…"),T("Поиск"));
            var fresh=DateTime.UtcNow-selectedAt<TimeSpan.FromSeconds(8)?target:await Servers.Observe(place,target.id,s.Pages,CancellationToken.None);
            if(target!=selected || IsDisposed || quitting)return;
            if(fresh==null || fresh.playing>=fresh.maxPlayers){
                if(!recent.Contains(target.id))recent.Enqueue(target.id);
                while(recent.Count>8)recent.Dequeue();
                Say(T("Сервер исчез или заполнен. Нажмите поиск ещё раз."),T("Нет результата"));return;
            }
            Say(T("Открываем Roblox…"),T("Подключение"));
            Process.Start(new ProcessStartInfo(Servers.DirectJoin(place,target.id)){UseShellExecute=true});
            if(!recent.Contains(selected.id))recent.Enqueue(selected.id);while(recent.Count>8)recent.Dequeue();
            Say(T("Переход передан"),T("Переход передан"));
            if(s.Sound)System.Media.SystemSounds.Asterisk.Play();
        }catch(System.Net.Http.HttpRequestException){if(target==selected && !IsDisposed)Say(T("Не удалось проверить сервер. Повторите поиск."),T("Ошибка"),true);}
        catch(Exception){if(target==selected && !IsDisposed)Say(T("Не удалось открыть Roblox."),T("Ошибка"),true);}
        finally{checkingJoin=false;if(!IsDisposed)go.Enabled=next.Enabled=join.Enabled=true;}
    }
    static string KeyName(int code,int mods){return ((mods&2)!=0?"Ctrl + ":"")+((mods&1)!=0?"Alt + ":"")+((mods&4)!=0?"Shift + ":"")+((Keys)code).ToString();}
    void Settings(){
        bool restore=hud.Visible;hud.Hide();editing=true;
        using(var f=new Form{Icon=Icon,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Text=T("Настройки"),ClientSize=new Size(430,505),StartPosition=FormStartPosition.CenterParent}){
            Put(f,new Label{Text=T("Настройки"),Font=new Font(Font.FontFamily,17,FontStyle.Bold)},18,14,350,37);
            var search=new Panel(); var display=new Panel();
            Put(f,search,18,100,398,329);Put(f,display,18,100,398,329);
            Btn(f,T("Поиск серверов"),18,55,190,32,()=>{search.Show();display.Hide();});
            Btn(f,T("Оформление и панель"),214,55,198,32,()=>{search.Hide();display.Show();});
            display.Hide();
            var title=new Label{Text=T("Приоритет поиска")};Put(search,title,0,0,370,24);
            var cap=new CheckBox{Text=T("Ограничить число игроков"),Checked=s.Mode==2};
            Put(search,cap,0,29,260,30);
            var limit=Number(1,1000,s.Limit);Put(search,limit,275,29,110,28);
            cap.CheckedChanged+=(o,e)=>limit.Enabled=cap.Checked;limit.Enabled=cap.Checked;
            Put(search,new Label{Text=T("Сначала меньше игроков, затем ниже пинг.")},0,67,389,28);
            Put(search,new Label{Text=T("Глубина поиска")},0,104,166,25);
            var pages=Choice(new[]{T("Быстрый"),T("Обычный"),T("Глубокий")},s.Pages<=1?0:s.Pages<=3?1:2);
            Put(search,pages,177,101,212,28);
            var hint=new Label{Tag="caption"};Put(search,hint,0,137,392,46);
            string[] hints={T("До 100 серверов · быстрый переход."),T("До 300 серверов · больше вариантов для сравнения."),T("До 800 серверов · самый подробный поиск.")};
            pages.SelectedIndexChanged+=(o,e)=>hint.Text=hints[pages.SelectedIndex];hint.Text=hints[pages.SelectedIndex];
            Put(search,new Label{Text=T("Place ID игры")},0,192,160,26);
            var place=new TextBox{Text=s.Place};Put(search,place,177,189,212,28);
            int y=5;
            Action<string,Control> row=(text,c)=>{Put(display,new Label{Text=text},0,y+3,171,28);Put(display,c,177,y,212,28);y+=39;};
            var theme=Choice(new[]{"Graphite","Midnight","Light"},s.Theme);row(T("Тема"),theme);
            var slider=new Panel();row(T("Прозрачность"),slider);
            var alpha=new TrackBar{Minimum=0,Maximum=55,Value=100-s.Alpha,TickStyle=TickStyle.None,AutoSize=false};
            Put(slider,alpha,0,0,155,26);var percent=new Label();Put(slider,percent,159,2,52,24);
            alpha.ValueChanged+=(o,e)=>percent.Text=alpha.Value+" %";percent.Text=alpha.Value+" %";
            int code=s.KeyCode==0?(int)Keys.F1+s.Hotkey-1:s.KeyCode,mods=s.Modifiers;
            var key=new TextBox{ReadOnly=true,Text=KeyName(code,mods)};
            key.PreviewKeyDown+=(o,e)=>e.IsInputKey=true;
            key.KeyDown+=(o,e)=>{e.SuppressKeyPress=true;
                if(e.KeyCode==Keys.ControlKey||e.KeyCode==Keys.ShiftKey||e.KeyCode==Keys.Menu)return;
                code=e.KeyValue;mods=(e.Alt?1:0)|(e.Control?2:0)|(e.Shift?4:0);key.Text=KeyName(code,mods);};
            row(T("Клавиша панели"),key);
            var language=Choice(new[]{"Русский","English"},s.Language=="ru"?0:1);row("Язык / Language",language);
            var autoJoin=new SlideSwitch{Checked=s.AutoJoin};row(T("Сразу переходить"),autoJoin);
            var sound=new SlideSwitch{Checked=s.Sound};row(T("Звук при переходе"),sound);
            var motion=Choice(new[]{"Calm","Smooth","Tactile","Reduced Motion"},s.Motion);
            row(T("Плавность интерфейса"),motion);
            var preview=new Panel();Put(display,preview,0,277,389,49);
            var notice=new Label{Text=T("Готово")};Put(preview,notice,221,14,155,28);
            var sample=(SoftButton)Btn(preview,T("Попробовать"),8,8,143,32,()=>notice.Text=T("Готово ✓"));
            var toggle=new SlideSwitch();Put(preview,toggle,164,9,48,29);
            Action render=()=>{
                bool light=theme.SelectedIndex==2;
                preview.BackColor=light?Color.WhiteSmoke:theme.SelectedIndex==1?Color.FromArgb(20,20,22):Color.FromArgb(36,36,36);
                notice.ForeColor=light?Color.Black:Color.WhiteSmoke;sample.ForeColor=Color.Black;sample.BackColor=Color.FromArgb(163,210,187);
                sample.Motion=toggle.Motion=motion.SelectedIndex;
            };
            motion.SelectedIndexChanged+=(o,e)=>render();theme.SelectedIndexChanged+=(o,e)=>render();
            Btn(f,T("Сохранить"),20,454,190,38,()=>{if(!State.Valid(place.Text.Trim())){MessageBox.Show(f,T("Введите числовой Place ID."));return;}
                if(code!=(s.KeyCode==0?(int)Keys.F1+s.Hotkey-1:s.KeyCode)||mods!=s.Modifiers){
                    if(!RegisterHotKey(Handle,2,(uint)(mods|0x4000),(uint)code)){MessageBox.Show(f,T("Клавиша занята. Выберите другую."));return;}
                    UnregisterHotKey(Handle,2);
                }
                s.Place=place.Text.Trim();s.Mode=cap.Checked?2:0;s.Limit=(int)limit.Value;s.Pages=new[]{1,3,8}[pages.SelectedIndex];s.Motion=motion.SelectedIndex;s.Theme=theme.SelectedIndex;s.Alpha=100-alpha.Value;s.KeyCode=code;s.Modifiers=mods;s.Language=language.SelectedIndex==0?"ru":"en";s.Sound=sound.Checked;s.AutoJoin=autoJoin.Checked;f.Close();});
            Btn(f,T("По умолчанию"),218,454,190,38,()=>{s=new State();f.Close();});
            PaintForm(f);render();f.ShowDialog(this);Apply();Bind();if(!s.Save())Say(T("Не удалось сохранить настройки"));
            RefreshLanguage(this);RefreshLanguage(hud);TrayMenu();Say(T("Готово к поиску"));editing=false;if(restore)Toggle();
        }
    }
    static NumericUpDown Number(int min,int max,int val){return new NumericUpDown{Minimum=min,Maximum=max,Value=val};}
    static ComboBox Choice(string[] items,int index){var c=new ComboBox{FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList};c.Items.AddRange(items);c.SelectedIndex=index;return c;}
    [STAThread] static void Main(){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Window());}
}
