using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Serialization;

namespace Avocado {
public static class Pvm {
    public static decimal Exclude(decimal gross) {
        return decimal.Round(gross/1.21m,2,MidpointRounding.AwayFromZero);
    }
}
public class Entry {
    public string Workplace {get;set;}
    public decimal Sales {get;set;}
    public bool ExcludesPvm {get;set;}
    public Entry() {}
    public Entry(string label, decimal amount) { Workplace=label; Sales=amount; }
}
public class Plan {
    public string Month, Person;
    public bool ReportBasisReviewed;
    public bool ManualReference;
    public decimal Target, Extra;
    public int Days;
    public List<Entry> Entries = new List<Entry>();
    public decimal Made { get {return Entries.Where(e=>e.ExcludesPvm).Sum(e=>e.Sales)
            + Pvm.Exclude(Entries.Where(e=>!e.ExcludesPvm).Sum(e=>e.Sales));} }

    public static decimal Round(decimal x) {return Math.Round(x,0,MidpointRounding.AwayFromZero);}
}
public class Settings {
    public string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvocadoPortfolio","DemoJournals");
    public List<Plan> Plans=new List<Plan>();
    public Plan Get(string month,string person) {
        Plan p=Plans.Find(a=>a.Month==month && a.Person==person);

        if(p!=null) {
            p.ReportBasisReviewed=true;
            return p;
        }

        p=new Plan {
            Month=month,
            Person=person,
            ReportBasisReviewed=true,
            Target=0,
            Days=0,
            Extra=0
        };

        Plans.Add(p);
        return p;
    }
    static string FileName {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvocadoPortfolio","settings.xml");}}
    public static Settings Load() {
        if(!File.Exists(FileName))return new Settings();
        using(var s=File.OpenRead(FileName))return (Settings)new XmlSerializer(typeof(Settings)).Deserialize(s);
    }
    public void Save() {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        string temp=FileName+".tmp";
        using(var s=File.Create(temp))new XmlSerializer(typeof(Settings)).Serialize(s,this);
        if(File.Exists(FileName))File.Replace(temp,FileName,null);else File.Move(temp,FileName);
    }
}
public class Check {
    public string Id, Cashier, Time;
    public decimal Net;
    public bool Refund;
}
public sealed class MonthlyJournal {
    class CachedFile {
        public long Size, Modified;
        public List<Check> Rows;
    }
    Dictionary<string,CachedFile> files=new Dictionary<string,CachedFile>(StringComparer.OrdinalIgnoreCase);
    public readonly Dictionary<string,decimal> Totals=new Dictionary<string,decimal>();
    public string Status {get;private set;}
    public bool Available {get;private set;}
    string selection;

    internal static string Worker(string cashier) {
        string code=Regex.Replace(
            cashier??"",
            @"[.\s]",
            ""
        ).ToUpperInvariant();

        switch(code) {
            case "EMPLOYEEA": return "EmployeeA";
            case "EMPLOYEEB": return "EmployeeB";
            default: return null;
        }
    }
    public bool Refresh(string folder,string month) {
        string key=folder+"|"+month;
        try {
            var next=new Dictionary<string,CachedFile>(StringComparer.OrdinalIgnoreCase);
            bool changed=selection!=key || !Available;
            foreach(string path in Directory.GetFiles(folder,"*_"+month.Replace("-","")+"??_*.txt")){
                var info=new FileInfo(path);
                CachedFile cached;
                if(!files.TryGetValue(path,out cached) || cached.Size!=info.Length || cached.Modified!=info.LastWriteTimeUtc.Ticks){
                    cached=new CachedFile{Size=info.Length,Modified=info.LastWriteTimeUtc.Ticks,Rows=Journal.Read(path).ToList()};
                    changed=true;
                }
                next.Add(path,cached);
            }
            if(!changed && next.Count==files.Count)return false;
            var seen=new HashSet<string>();
            var days=new HashSet<string>();
            decimal unassigned=0;int unknown=0;
            Totals.Clear();Totals.Add("EmployeeA",0);Totals.Add("EmployeeB",0);
            foreach(Check receipt in next.Values.SelectMany(file=>file.Rows)){
                if(!receipt.Time.StartsWith(month+"-",StringComparison.Ordinal) || !seen.Add(receipt.Id))continue;
                days.Add(receipt.Time.Substring(0,10));
                decimal amount=receipt.Refund?-Math.Abs(receipt.Net):receipt.Net;
                string worker=Worker(receipt.Cashier);
                if(worker==null){unassigned+=amount;unknown++;}else Totals[worker]+=amount;
            }
            Status=next.Count+" journal(s) · "+days.Count+" day(s) with receipts · "+seen.Count+" receipts";
            if(unknown>0)Status+=" · Unassigned: "+unknown+" ("+unassigned.ToString("N2")+" €)";
            files=next;selection=key;Available=true;
            return true;
        }catch(Exception ex){
            string message="Monthly journals unavailable · "+ex.Message;
            bool changed=Available || Status!=message || selection!=key;
            Available=false;Status=message;selection=key;return changed;
        }
    }
}
public static class Journal {
    const string End="-- SAUGOS MODULIO PARAŠO PABAIGA --";
    static string Field(string record,string pattern) {
        Match m=Regex.Match(record,pattern,RegexOptions.Multiline);
        return m.Success?m.Groups[1].Value.Trim():null;
    }
    static decimal ParseMoney(string value){return decimal.Parse(value.Replace(',','.'),CultureInfo.InvariantCulture);}
    public static IEnumerable<Check> Read(string path) {
        string data;
        using(var s=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var reader=new StreamReader(s,Encoding.GetEncoding(1257),true))data=reader.ReadToEnd();
        int start=0,end;
        while((end=data.IndexOf(End,start,StringComparison.Ordinal))>=0) {
            string record=data.Substring(start,end-start);start=end+End.Length;
            bool refund=Regex.IsMatch(record,@"(?m)^Nefiskalinis[ \t]+Grąžinimas[ \t]*\r?$");
            if(!refund && !Regex.IsMatch(record,@"(?m)^Fiskalinis[ \t]*\r?$"))continue;
            string amount=Field(record,refund?@"^GRĄŽINAMA SUMA[ \t]+([\d,]+)\s*$":@"^MOKĖTI[ \t]+([\d,]+)\s*$");
            string id=Field(record,@"^Kvitas Nr\.[ \t]+(\d+)"), register=Field(record,@"^EKA Nr\.:\s*([^\r\n]+)");
            string stamp=Field(record,@"^(\d{4}-\d\d-\d\d[ \t]+\d\d:\d\d:\d\d)\s*$");
            if(amount==null || id==null || register==null || stamp==null)continue;
            // Use the fiscal tax base so per-receipt rounding agrees with the register.
            var taxRows=Regex.Matches(record,@"(?m)^[A-Z]=PVM[ \t]+[\d,]+%[ \t]*\|[ \t]*-?[\d,]+[ \t]*\|[ \t]*(-?[\d,]+)[ \t]*\|[ \t]*-?[\d,]+[ \t]*\r?$");
            decimal net;
            if(taxRows.Count>0)net=taxRows.Cast<Match>().Sum(row=>ParseMoney(row.Groups[1].Value));
            else {
                string beforeCashRounding=Field(record,@"^SUMA VISO[ \t]+([\d,]+)\s*$");
                net=Pvm.Exclude(ParseMoney(beforeCashRounding??amount));
            }
            yield return new Check{Id=register+"/"+id,Time=Regex.Replace(stamp,@"\s+"," "),Net=net,
                Cashier=Field(record,@"^Kasininkas:[ \t]*(.+)$")??"—",Refund=refund};
        }
    }
}
}
