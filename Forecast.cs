using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Avocado {
public sealed class ShiftModel {
    readonly Dictionary<DateTime,decimal> shifts=new Dictionary<DateTime,decimal>();
    readonly HashSet<DateTime> saleDays=new HashSet<DateTime>();
    readonly decimal[] estimates=new decimal[7];
    public int Count {get{return saleDays.Count;}}

    readonly Dictionary<DateTime,decimal> comparisons=new Dictionary<DateTime,decimal>();
    public decimal? LastYear(DateTime date){
        decimal value;
        if(comparisons.TryGetValue(date,out value))return value;
        return null;
    }

    public void Add(DateTime date,Check receipt,decimal amount,bool priorYear){
        if(priorYear){
            DateTime target=date.AddYears(1);
            decimal prior;
            comparisons.TryGetValue(target,out prior);
            comparisons[target]=prior+amount;
            return;
        }
        decimal total;
        shifts.TryGetValue(date,out total);
        shifts[date]=total+amount;
        if(!receipt.Refund)saleDays.Add(date);
    }

    public void Fit(DateTime today){
        if(Count<3)return;
        decimal total=0,weight=0;
        var sums=new decimal[7];
        var weights=new decimal[7];
        foreach(var day in saleDays){
            int index=(int)day.DayOfWeek;
            decimal w=(decimal)Math.Pow(0.5,(today-day).TotalDays/60);
            sums[index]+=w*shifts[day];
            weights[index]+=w;
            total+=w*shifts[day];
            weight+=w;
        }
        // Weighted ridge regression on weekday indicators, centered on the worker mean.
        decimal mean=total/weight;
        const decimal penalty=3m;
        for(int i=0;i<7;i++)
            estimates[i]=Math.Max(0,(sums[i]+penalty*mean)/(weights[i]+penalty));
    }

    public decimal? Predict(DateTime date){
        if(Forecast.Closed(date))return 0m;
        decimal? prior=LastYear(date);
        if(Count<3)return prior.HasValue?(decimal?)Math.Max(0m,prior.Value):null;
        decimal weekday=estimates[(int)date.DayOfWeek];
        if(!prior.HasValue || prior.Value<=0)return weekday;
        return (prior.Value+weekday)/2m;
    }
}

public sealed class Forecast {
    public readonly ShiftModel EmployeeA=new ShiftModel();
    public readonly ShiftModel EmployeeB=new ShiftModel();
    public static bool Closed(DateTime date){return date.Month==1 && date.Day==1;}

    public static Forecast Train(string folder,DateTime today){
        var result=new Forecast();
        var seen=new HashSet<string>();
        today=today.Date;
        var start=today.AddDays(-180);
        var comparisons=new HashSet<DateTime>();
        for(int i=1;i<=30;i++){
            var target=today.AddDays(i);
            if(target.Month!=2 || target.Day!=29)comparisons.Add(target.AddYears(-1));
        }
        foreach(string path in Directory.EnumerateFiles(folder,"*_????????_*.txt")){
            Match match=Regex.Match(Path.GetFileName(path),@"_(\d{8})_");
            DateTime fileDate;
            if(!DateTime.TryParseExact(match.Groups[1].Value,"yyyyMMdd",CultureInfo.InvariantCulture,
                DateTimeStyles.None,out fileDate) || (fileDate<start && !comparisons.Contains(fileDate)) || fileDate>=today)continue;
            foreach(var check in Journal.Read(path)){
                DateTime date;
                if(!DateTime.TryParseExact(check.Time.Substring(0,10),"yyyy-MM-dd",CultureInfo.InvariantCulture,
                    DateTimeStyles.None,out date) || date>=today)continue;
                bool priorYear=comparisons.Contains(date);
                if(!priorYear && (date<start || Closed(date)))continue;
                if(!seen.Add(check.Time.Substring(0,10)+"/"+check.Id))continue;
                decimal amount=check.Refund?-Math.Abs(check.Net):check.Net;
                switch(MonthlyJournal.Worker(check.Cashier)){
                    case "EmployeeA":result.EmployeeA.Add(date,check,amount,priorYear);break;
                    case "EmployeeB":result.EmployeeB.Add(date,check,amount,priorYear);break;
                }
            }
        }
        result.EmployeeA.Fit(today);
        result.EmployeeB.Fit(today);
        return result;
    }
}

sealed class ForecastView {
    readonly Settings settings;
    readonly DataGridView grid=new DataGridView();
    readonly Label status=UI.Text("",10);
    readonly Button refresh;
    int request;
    public DateTime Day {get;private set;}

    public ForecastView(FlowLayoutPanel page,Settings settings){
        this.settings=settings;
        var row=UI.Row();
        row.Controls.Add(UI.Text("Next 30 days · excluding PVM",17,true));
        refresh=UI.Button("Refresh history",LoadHistory);
        row.Controls.Add(refresh);
        page.Controls.Add(row);
        page.Controls.Add(UI.Text("Forecast per shift · Last year shows actual sales on the same calendar date.",10));
        status.MaximumSize=new Size(680,0);
        page.Controls.Add(status);
        UI.StyleGrid(grid);
        grid.Size=new Size(860,370);
        grid.ColumnHeadersHeight=46;
        grid.RowTemplate.Height=36;
        grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
        grid.ReadOnly=true;
        grid.AllowUserToAddRows=false;
        grid.RowHeadersVisible=false;
        grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        foreach(string title in new[]{"Forecast date","Prior date","EmployeeA forecast","EmployeeA last year","EmployeeB forecast","EmployeeB last year"}){
            int index=grid.Columns.Add(title,title);
            grid.Columns[index].SortMode=DataGridViewColumnSortMode.NotSortable;
        }
        page.Controls.Add(grid);
        page.Controls.Add(UI.Text("50% same date last year + 50% recent weekday estimate when both are available. A dash means missing data.",9));
    }

    static string MoneyOrDash(decimal? value){
        return value.HasValue?UI.Money(value.Value):"—";
    }

    internal void ShowResults(Forecast results,DateTime today){
        status.Text="Recent days with sales · EmployeeA "+results.EmployeeA.Count+"   /   EmployeeB "+results.EmployeeB.Count;
        for(int i=1;i<=30;i++){
            var date=today.AddDays(i);
            bool closed=Forecast.Closed(date);
            string priorDate=date.Month==2 && date.Day==29?"—":date.AddYears(-1).ToString("dd MMM yyyy");
            int index=grid.Rows.Add(date.ToString("dd MMM yyyy")+(closed?" · Closed":""),priorDate,
                MoneyOrDash(results.EmployeeA.Predict(date)),MoneyOrDash(results.EmployeeA.LastYear(date)),
                MoneyOrDash(results.EmployeeB.Predict(date)),MoneyOrDash(results.EmployeeB.LastYear(date)));
            if(closed)grid.Rows[index].DefaultCellStyle.ForeColor=UI.Accent;
        }
    }

    public async void LoadHistory(){
        int current=++request;
        Day=DateTime.Today;
        DateTime today=Day;
        string folder=settings.Folder;
        refresh.Enabled=false;
        status.Text="Reading past journals…";
        grid.Rows.Clear();
        try{
            var results=await Task.Run(()=>Forecast.Train(folder,today));
            if(grid.IsDisposed || current!=request)return;
            ShowResults(results,today);
        }catch(Exception ex){
            if(!grid.IsDisposed && current==request)status.Text="Forecast unavailable · "+ex.Message;
        }finally{
            if(!grid.IsDisposed && current==request)refresh.Enabled=true;
        }
    }
}
}
