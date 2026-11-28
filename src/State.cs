using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
public class State {
    public string Place="107778070777162";
    public int Mode=0, Limit=3, Pages=3, Theme=0, Alpha=94, X=-1, Y=-1, Hotkey=8;
    public string Language=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru"?"ru":"en";
    public int KeyCode=0, Modifiers=3;
    public int Motion=0;
    public bool AutoJoin=true, Sound=false;
    static readonly string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Server Hopper","settings.json");
    public static State Load(){
        try {
            var s=new JavaScriptSerializer().Deserialize<State>(File.ReadAllText(path));
            if(s==null || s.Mode<0 || s.Mode>2 || s.Theme<0 || s.Theme>2 || s.Alpha<45 || s.Alpha>100 || s.Pages<1 || s.Pages>8 || s.Limit<1 || s.Limit>1000 || s.Hotkey<6 || s.Hotkey>10) return new State();
            if(s.Motion<0 || s.Motion>3)s.Motion=0;
            if(!Valid(s.Place)) s.Place=new State().Place;
            s.Save(); // Rewrite legacy settings without stored visits.
            return s;
        }catch{return new State();}
    }
    public static bool Valid(string place){return place!=null && System.Text.RegularExpressions.Regex.IsMatch(place,@"^[1-9][0-9]{0,19}$");}
    public bool Save(){
        string temp=path+"."+Guid.NewGuid()+".tmp";
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temp,new JavaScriptSerializer().Serialize(this));
            if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
            return true;
        }catch{return false;}finally{try{File.Delete(temp);}catch{}}
    }
}
