using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Globalization;
using System.Threading;

namespace Avocado {
static class UI {
    public static readonly Color Ink=Color.FromArgb(230,241,255), Muted=Color.FromArgb(163,186,215), Paper=Color.FromArgb(6,10,19), Surface=Color.FromArgb(15,29,51), Accent=Color.FromArgb(99,222,255), Line=Color.FromArgb(41,63,93);
    public static string Money(decimal n){return n.ToString("N2",CultureInfo.GetCultureInfo("lt-LT"))+" €";}
    public static Label Text(string str,int size,bool bold=false){return new Label{Text=str,AutoSize=true,BackColor=Color.Transparent,ForeColor=bold?Ink:Muted,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),Margin=new Padding(5,5,9,5)};}
    public static Button Button(string label,Action click){var b=new Button{Text=label,AutoSize=true,Height=33,FlatStyle=FlatStyle.Flat,BackColor=Surface,ForeColor=Ink,Padding=new Padding(8,3,8,3)};b.FlatAppearance.BorderColor=Line;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(31,59,96);b.Cursor=Cursors.Hand;b.Click+=(s,e)=>click();return b;}
    public static FlowLayoutPanel Stack(){return new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=new Padding(0)};}
    public static FlowLayoutPanel Row(){return new FlowLayoutPanel{AutoSize=true,WrapContents=false};}
    public static FlowLayoutPanel Page(Panel host,out Panel page){
        page=new Panel{AutoScroll=true,BackColor=Paper,Dock=DockStyle.Fill};
        host.Controls.Add(page);var box=Stack();box.Location=new Point(20,14);page.Controls.Add(box);return box;
    }
    public static void StyleGrid(DataGridView g){
        g.EnableHeadersVisualStyles=false;g.BackgroundColor=Surface;g.GridColor=Line;g.BorderStyle=BorderStyle.None;
        g.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;g.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        g.DefaultCellStyle.BackColor=Surface;g.DefaultCellStyle.ForeColor=Ink;g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(12,23,41);
        g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(32,64,100);g.DefaultCellStyle.SelectionForeColor=Color.White;
        g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(23,42,69);g.ColumnHeadersDefaultCellStyle.ForeColor=Accent;
        g.RowHeadersDefaultCellStyle=g.ColumnHeadersDefaultCellStyle.Clone();g.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight=34;g.RowTemplate.Height=29;g.DefaultCellStyle.Padding=new Padding(6,0,6,0);
    }
}
class Editor:Form {
    NumericUpDown target,days,extra;
    DataGridView grid=new DataGridView();
    Label error=UI.Text("",9);
    NumericUpDown Input(FlowLayoutPanel row,string label,decimal value,int decimals) {
        row.Controls.Add(UI.Text(label,10));var n=new NumericUpDown{BackColor=UI.Surface,ForeColor=UI.Ink,Width=115,Maximum=1000000000,DecimalPlaces=decimals,ThousandsSeparator=true,Value=value};row.Controls.Add(n);return n;
    }
    public Editor(Plan p,Settings settings) {
        Text=p.Person+" · "+p.Month; Font=new Font("Segoe UI",10);BackColor=UI.Paper;ClientSize=new Size(660,525);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        var body=UI.Stack();body.Padding=new Padding(14);Controls.Add(body);
        body.Controls.Add(UI.Text(Text,18,true));var r=UI.Row();body.Controls.Add(r);
        target=Input(r,"Target excl. PVM (€)",p.Target,2);days=Input(r,"Workdays left",p.Days,0);days.Maximum=31;
        r=UI.Row();body.Controls.Add(r);extra=Input(r,"Additional payout (€)",p.Extra,2);
        var manual=new CheckBox{AutoSize=true,ForeColor=UI.Ink,Checked=p.ManualReference,
            Text="Use manual reference instead of the live journal total",Margin=new Padding(6,10,6,6)};
        body.Controls.Add(manual);
        grid.Enabled=manual.Checked;
        manual.CheckedChanged+=(sender,args)=>grid.Enabled=manual.Checked;
        UI.StyleGrid(grid);grid.Size=new Size(607,235);grid.AllowUserToResizeRows=false;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        grid.Columns.Add("label","Workplace / shift");grid.Columns.Add("sales","Sales entered (€)");
        grid.Columns.Add(new DataGridViewCheckBoxColumn{Name="net",HeaderText="Already excl. PVM"});
        foreach(var entry in p.Entries)grid.Rows.Add(entry.Workplace,entry.Sales.ToString("0.00",CultureInfo.CurrentCulture),entry.ExcludesPvm);
        body.Controls.Add(grid);body.Controls.Add(error);r=UI.Row();body.Controls.Add(r);
        r.Controls.Add(UI.Button("Save plan",()=>{
            if(!grid.EndEdit())return;
            var entries=new List<Entry>();
            foreach(DataGridViewRow line in grid.Rows) {
                if(line.IsNewRow)continue;string label=Convert.ToString(line.Cells[0].Value).Trim();
                string value=Convert.ToString(line.Cells[1].Value).Trim().Replace(',','.');
                if(label=="" && value=="")continue;
                decimal n=0;if(value!="" && (!decimal.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||n>1000000000m||decimal.Round(n,2)!=n)){error.Text="Enter a sales amount with up to two decimal places in row "+(line.Index+1)+".";return;}
                entries.Add(new Entry(label,n){ExcludesPvm=Convert.ToBoolean(line.Cells["net"].Value)});
            }
            var updated=new Plan{ManualReference=manual.Checked,ReportBasisReviewed=true,Month=p.Month,Person=p.Person,Target=target.Value,Days=(int)days.Value,Extra=extra.Value,Entries=entries};
            int index=settings.Plans.IndexOf(p);settings.Plans[index]=updated;
            try{settings.Save();DialogResult=DialogResult.OK;}catch(Exception ex){settings.Plans[index]=p;MessageBox.Show(ex.Message);}
        }));
        r.Controls.Add(UI.Button("Cancel",()=>Close()));
    }
}
class Dashboard:Form {
    Settings settings;
    FlowLayoutPanel live,months,people;
    Label status,dateLabel,breakdown;
    Reading[] numbers=new Reading[4];
    DataGridView receipts=new DataGridView();
    string review,signature;
    DateTimePicker month;
    readonly MonthlyJournal monthlyJournal=new MonthlyJournal();
    Label monthStatus=UI.Text("",10);
    string SelectedMonth {get{return month.Value.ToString("yyyy-MM",CultureInfo.InvariantCulture);}}
    System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=3000};
    public Dashboard(Settings s, string journalPath = null) {
        review=journalPath;
        settings=s;Text="Avocado · Sales dashboard";Font=new Font("Segoe UI",10);BackColor=UI.Paper;ClientSize=new Size(988,698);MinimumSize=new Size(760,560);StartPosition=FormStartPosition.CenterScreen;
        var host=new Panel{Dock=DockStyle.Fill};
        var nav=new FlowLayoutPanel{Dock=DockStyle.Top,Height=49,Padding=new Padding(17,2,0,0),BackColor=Color.FromArgb(10,18,32)};
        Controls.Add(host);Controls.Add(nav);Controls.Add(new Masthead());
        Panel journalPage,planPage;live=UI.Page(host,out journalPage);months=UI.Page(host,out planPage);
        var daily=UI.Button("Daily journal",()=>journalPage.BringToFront());
        var monthly=UI.Button("Monthly plans",()=>planPage.BringToFront());
        Panel forecastPage;
        var forecast=new ForecastView(UI.Page(host,out forecastPage),settings);
        var predict=UI.Button("Sales forecast",()=>{forecastPage.BringToFront();forecast.LoadHistory();});
        foreach(var button in new[]{daily,monthly,predict}){
            nav.Controls.Add(button);
            button.Click+=(sender,args)=>{
                foreach(Button item in nav.Controls){
                    item.FlatAppearance.BorderColor=item==sender?UI.Accent:UI.Line;
                    item.ForeColor=item==sender?UI.Accent:UI.Muted;
                }
            };
        }
        daily.FlatAppearance.BorderColor=UI.Accent;
        daily.ForeColor=UI.Accent;
        journalPage.BringToFront();
        dateLabel=UI.Text("",17,true);live.Controls.Add(dateLabel);
        var actions=UI.Row();live.Controls.Add(actions);
        actions.Controls.Add(UI.Button("Watch today",()=>{review=null;RefreshJournal(true);}));
        actions.Controls.Add(UI.Button("Open journal…",()=>{using(var dlg=new OpenFileDialog{Filter="Journal files (*.txt)|*.txt|All files|*.*"})if(dlg.ShowDialog()==DialogResult.OK){review=dlg.FileName;RefreshJournal(true);}}));
        actions.Controls.Add(UI.Button("Choose journal folder…",()=>{using(var dlg=new FolderBrowserDialog{SelectedPath=settings.Folder})if(dlg.ShowDialog()==DialogResult.OK){var old=settings.Folder;settings.Folder=dlg.SelectedPath;try{settings.Save();}catch(Exception ex){settings.Folder=old;MessageBox.Show(ex.Message);return;}review=null;RefreshJournal(true);}}));
        status=UI.Text("",10);status.MaximumSize=new Size(900,0);live.Controls.Add(status);
        var cards=UI.Row();live.Controls.Add(cards);string[] labels={"SALES EXCL. PVM","AVERAGE CHECK","HIGHEST CHECK","LOWEST CHECK"};
        cards.Margin=new Padding(5,10,0,8);
        var colors=new[]{UI.Accent,Color.FromArgb(112,164,255),Color.FromArgb(152,150,255),Color.FromArgb(86,194,225)};
        for(int i=0;i<4;i++){numbers[i]=new Reading(labels[i],colors[i]);cards.Controls.Add(numbers[i]);}
        breakdown=UI.Text("",10);live.Controls.Add(breakdown);live.Controls.Add(UI.Text("Receipt activity",14,true));
        receipts.Size=new Size(760,294);receipts.ReadOnly=true;receipts.AllowUserToAddRows=false;receipts.RowHeadersVisible=false;receipts.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;UI.StyleGrid(receipts);receipts.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        foreach(var h in new[]{"Time","Receipt","Cashier","Type","Excl. PVM"})receipts.Columns.Add(h,h);live.Controls.Add(receipts);
        receipts.Columns["Excl. PVM"].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        Action resize=()=>{int width=Math.Max(650,journalPage.ClientSize.Width-58);foreach(var card in numbers)card.Width=(width-27)/4;receipts.Width=width;receipts.Height=Math.Max(180,journalPage.ClientSize.Height-receipts.Top-40);};
        journalPage.SizeChanged+=(a,b)=>resize();Shown+=(a,b)=>resize();
        months.Controls.Add(UI.Text("Monthly plans · excluding PVM",17,true));var bar=UI.Row();months.Controls.Add(bar);bar.Controls.Add(UI.Text("Plan month",11));
        month=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="MMMM yyyy",ShowUpDown=true,Width=170};bar.Controls.Add(month);
        monthStatus.MaximumSize=new Size(880,0);months.Controls.Add(monthStatus);
        people=UI.Row();months.Controls.Add(people);month.ValueChanged+=(a,b)=>RefreshMonth(true);RefreshMonth(true);
        RefreshJournal(true);timer.Tick+=(a,b)=>{RefreshJournal(false);RefreshMonth(false);
            if(host.Controls[0]==forecastPage && forecast.Day!=DateTime.Today)forecast.LoadHistory();};timer.Start();FormClosed+=(a,b)=>timer.Dispose();
    }
    void RefreshMonth(bool force){
        if(monthlyJournal.Refresh(settings.Folder,SelectedMonth) || force)DrawPlans();
    }
    void DrawPlans(){
        monthStatus.Text=monthlyJournal.Status;
        while(people.Controls.Count>0)people.Controls[0].Dispose();
        foreach(string person in new[]{"EmployeeA","EmployeeB"}){
            var p=settings.Get(SelectedMonth,person);
            bool available=monthlyJournal.Available;
            decimal made=available?monthlyJournal.Totals[person]:0;
            decimal gap=Plan.Round(p.Target*.9501m-made);
            Func<decimal,string> actual=n=>available?UI.Money(n):"—";
            var col=UI.Stack();col.BackColor=UI.Surface;col.Margin=new Padding(4);col.Padding=new Padding(12);people.Controls.Add(col);
            col.Controls.Add(UI.Text(person,16,true));col.Controls.Add(UI.Text(actual(made)+"  journal sales",18,true));
            var track=new Panel{Size=new Size(300,4),BackColor=UI.Line,Margin=new Padding(6,3,6,10)};col.Controls.Add(track);
            track.Controls.Add(new Panel{Width=available && p.Target>0?(int)(300*Math.Min(1m,Math.Max(0m,made/p.Target))):0,Height=4,BackColor=UI.Accent});
            var table=new TableLayoutPanel{AutoSize=true,ColumnCount=2};col.Controls.Add(table);
            Action<string,string> line=(l,v)=>{table.Controls.Add(UI.Text(l,10));table.Controls.Add(UI.Text(v,10,true));};
            line(p.ManualReference?"Report · manual":"Report · automatic",p.ManualReference?UI.Money(p.Made):actual(made));
            line("Monthly target",UI.Money(p.Target));line("Plan reached",!available || p.Target==0?"—":(made/p.Target).ToString("P1"));
            line("Workdays left",p.Days.ToString());line("Daily minimum for 2%",p.Days==0?"—":actual(Plan.Round(gap/p.Days)));
            line("95% reference",UI.Money(p.Target*.95m));

            line("2.5% threshold · 105.01%",UI.Money(p.Target*1.0501m));line("Sales minus 2.5% threshold",actual(made-p.Target*1.0501m));
            line("Demo payout at 1%",UI.Money(p.Target*.01m+p.Extra));line("Demo payout at 1.5%",UI.Money(p.Target*.015m+p.Extra));
            col.Controls.Add(UI.Button("Edit plan & sales…",()=>{using(var edit=new Editor(p,settings))if(edit.ShowDialog(this)==DialogResult.OK)DrawPlans();}));
        }
    }
    void RefreshJournal(bool force) {
        DateTime day=DateTime.Today;dateLabel.Text=review==null?"Today · "+day.ToString("ddd, d MMM yyyy"):"Journal review";
        try {
            string[] files=review!=null?new[]{review}:Directory.GetFiles(settings.Folder,"*_"+day.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+"_*.txt");
            Array.Sort(files,StringComparer.OrdinalIgnoreCase);
            string key=day.Ticks+"|"+string.Join("|",files.Select(f=>{var i=new FileInfo(f);return f+"|"+i.Length+"|"+i.LastWriteTimeUtc.Ticks;}));
            if(!force && key==signature)return;
            var rows=files.SelectMany(Journal.Read).Where(x=>review!=null || x.Time.StartsWith(day.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))).GroupBy(x=>x.Id).Select(g=>g.First()).OrderByDescending(x=>x.Time).ToList();
            var sales=rows.Where(x=>!x.Refund).ToList();decimal total=sales.Sum(x=>x.Net),returned=rows.Where(x=>x.Refund).Sum(x=>x.Net);
            var trends=Enumerable.Range(0,4).Select(i=>new List<decimal>()).ToArray();
            decimal running=0,high=0,low=decimal.MaxValue;
            foreach(var sale in sales.AsEnumerable().Reverse()){
                running+=sale.Net;high=Math.Max(high,sale.Net);low=Math.Min(low,sale.Net);
                trends[0].Add(running);trends[1].Add(running/trends[0].Count);trends[2].Add(high);trends[3].Add(low);
            }
            for(int i=0;i<numbers.Length;i++)numbers[i].ShowReading(trends[i].Count>0?UI.Money(trends[i].Last()):i==0?UI.Money(0):"—",trends[i].ToArray());
            breakdown.Text=sales.Count+" sales     ·     Refunds "+UI.Money(returned)+"     ·     After refunds "+UI.Money(total-returned)+"     ·     All amounts exclude PVM";
            receipts.Rows.Clear();foreach(var x in rows)receipts.Rows.Add(x.Time,x.Id.Split('/').Last(),x.Cashier,x.Refund?"Refund":"Sale",UI.Money(x.Net));
            status.Text=(review!=null?"Reviewing  "+review:files.Length==0?"Waiting for today’s journal in  "+settings.Folder:"Watching  "+settings.Folder+"   ·   "+files.Length+" journal(s)")+"   ·   Refreshes every 3 s";signature=key;
        }catch(Exception ex){signature=null;foreach(var n in numbers)n.ShowReading("—",new decimal[0]);receipts.Rows.Clear();breakdown.Text="";status.Text="Waiting for journal access · "+ex.Message;}
    }
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        bool first;using(var mutex=new Mutex(true,@"Local\AvocadoPortfolioDashboard",out first)){
            if(!first){MessageBox.Show("Avocado is already open.");return;}
            try{Application.Run(new Dashboard(Settings.Load(),args.Length==1 ? args[0] : null));}catch(Exception ex){MessageBox.Show(ex.Message,"Avocado");}
        }
    }
}
}
