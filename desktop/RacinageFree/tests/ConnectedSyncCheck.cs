using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

namespace RacinageFreeDesktop {
  // No worker, server or real user profile. Exercise the actual queue and cache with synthetic receipts.
  internal static class ConnectedSyncCheck {
    private static int count;
    private static void Check(bool ok, string name) {
      if (!ok) throw new InvalidOperationException(name);
      count++;
    }

    private static int Main(string[] args) {
      string root = AppDomain.CurrentDomain.BaseDirectory;
      if (!new DirectoryInfo(root).Name.StartsWith("racinage-sync-test-")) return 2;
      BindingFlags fields = BindingFlags.Static | BindingFlags.NonPublic;
      foreach (string key in new[] { "Root", "DataDir", "MediaDir", "TokensDir" }) {
        string path = Path.Combine(root, key);
        Directory.CreateDirectory(path);
        typeof(PortablePaths).GetField(key, fields).SetValue(null, path);
      }
      LocalStore store = new LocalStore();
      Check(store.DatabasePath.StartsWith(root) && PortablePaths.TokensDir.StartsWith(root), "isolated profile");
      Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("en-GB");
      using (ConnectedMessaging sync = new ConnectedMessaging(store))
      using (SqliteDb db = new SqliteDb(store.DatabasePath)) {
        db.Exec("UPDATE connected_account SET state='connected',user_id='one';" +
          "INSERT INTO connected_conversations(long_id,kind,state,title_cipher,updated_at_utc) VALUES('first','group','active','','')");
        BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        string key = (string)typeof(ConnectedMessaging).GetField("contextKey", instance).GetValue(sync);
        Func<string,string,string,Dictionary<string,object>> action = (name,id,body) => sync.Action(
          new Dictionary<string,object> {{"action",name},{"context",key},{"item",id},{"conversation_id","first"},{"body",body}});
        Dictionary<string,object> same = new Dictionary<string,object> {{"action","queue_message"},{"context",key},
          {"conversation_id","first"},{"body","Meet on Saturday at 14:00"},{"request_id",Guid.NewGuid().ToString("D")}};
        sync.Action(same);
        sync.Action(same);
        Check((string)db.Scalar("SELECT COUNT(*) FROM connected_active_outbox") == "1", "duplicate local request coalesced");
        action("queue_message", "", "I can bring the photos <img>");
        string first = (string)db.Scalar("SELECT long_id FROM connected_active_outbox ORDER BY id LIMIT 1");
        string last = (string)db.Scalar("SELECT long_id FROM connected_active_outbox ORDER BY id DESC LIMIT 1");
        Check(first != last, "different items");
        Check(!((string)db.Scalar("SELECT payload_cipher FROM connected_outbox LIMIT 1")).Contains("Saturday"), "encrypted draft");
        db.Execute("UPDATE connected_outbox SET status='conflict',error_code='denied' WHERE long_id=?", first);
        string panel = (string)action("review","","")["html"];
        Check(panel.Contains("1 pending") && panel.Contains("1 to review") && panel.Contains("Saturday"), "mixed queue");
        Check(!panel.Contains("<img>") && panel.Contains("&lt;img&gt;"), "HTML escaped");
        if (args.Length == 1 && args[0] == "--preview") {
          db.Execute("UPDATE connected_conversations SET title_cipher=?", new ConnectedVault().EncryptString("Family reunion"));
          db.Exec("UPDATE connected_outbox SET created_at_utc='2026-12-10T12:30:00Z'");
          panel = ((string)action("review","","")["html"]).Replace(" &lt;img&gt;", "");
          string css = (string)typeof(LocalServer).GetMethod("Css", fields).Invoke(null, null);
          Console.WriteLine("<!doctype html><meta charset='utf-8'><style>" + css + "</style><main><section class='panel' data-sync-center>" + panel + "</section></main>");
          return 0;
        }
        File.WriteAllText(Path.Combine(root, "sync.js"), sync.Script("fixture"));
        Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
        Check(((string)action("review","","")["html"]).Contains("Réessayer"), "French");
        Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("en-GB");
        db.Exec("UPDATE connected_account SET user_id='two'");
        Check(!((string)action("review","","")["html"]).Contains("Saturday"), "other account hidden");
        foreach (string mutation in new[] {"retry","discard"}) {
          bool refused = false;
          try { action(mutation, first, ""); } catch (InvalidOperationException) { refused = true; }
          Check(refused, "other account " + mutation);
        }
        db.Exec("UPDATE connected_account SET user_id='one'");
        action("retry", first, "");
        Check((string)db.Scalar("SELECT status FROM connected_outbox WHERE long_id=?",first) == "queued", "stable retry key");
        bool stale = false;
        try { action("discard",first,""); } catch (InvalidOperationException) { stale = true; }
        Check(stale, "stale conflict control");
        MethodInfo confirm = typeof(ConnectedMessaging).GetMethod("ConfirmMessage", instance);
        Dictionary<string,string> row = db.QueryOne("SELECT * FROM connected_active_outbox WHERE long_id=?",first);
        foreach (ApiResult result in new[] {
          new ApiResult { Status=200, Body="<html>Sign in</html>" },
          new ApiResult { Status=201, Body="{}" }, new ApiResult { Status=202, Body="{}" },
          new ApiResult { Status=503, Body="{}" }, new ApiResult { Status=429, Body="{}" }
        }) {
          try { confirm.Invoke(sync,new object[]{db,row,result}); } catch (TargetInvocationException e) {
            if (!(e.InnerException is InvalidDataException || e.InnerException is InvalidOperationException)) throw;
          }
          Check((string)db.Scalar("SELECT status FROM connected_outbox WHERE long_id=?",first) == "queued", "no false receipt");
        }
        confirm.Invoke(sync,new object[]{db,row,new ApiResult{Status=422,Body="{}"}});
        action("discard",first,"");
        Check((string)db.Scalar("SELECT payload_cipher FROM connected_outbox WHERE long_id=?",first) == "", "single discard clears body");
        Check((string)db.Scalar("SELECT status FROM connected_outbox WHERE long_id=?",last) == "queued", "sibling edit unchanged");
        row = db.QueryOne("SELECT * FROM connected_active_outbox WHERE long_id=?",last);
        confirm.Invoke(sync,new object[]{db,row,new ApiResult{Status=200,Body=@"{""id"":""existing"",""sequence"":7}"}});
        Check((string)db.Scalar("SELECT status FROM connected_outbox WHERE long_id=?",last) == "sent", "idempotent receipt");
        Check(((string)action("review","","")["html"]).Contains("No messages"), "empty state");
        byte[] bytes = Encoding.UTF8.GetBytes("sample");
        string file = (string)sync.QueueFile(new MemoryStream(bytes), bytes.Length, "first", "notes.txt", "text/plain", key)["file_queue_id"];
        db.Execute("UPDATE connected_outbox SET status='conflict' WHERE long_id=?",file);
        string encrypted = (string)db.Scalar("SELECT encrypted_file_path FROM connected_outbox WHERE long_id=?",file);
        Check(File.Exists(encrypted), "encrypted upload kept");
        db.Execute("UPDATE connected_outbox SET status='uploaded' WHERE long_id=?",file);
        sync.Action(new Dictionary<string,object>{{"action","queue_message"},{"context",key},{"conversation_id","first"},
          {"body","Attached"},{"file_queue_ids",new object[]{file}}});
        bool blocked = false;
        try { sync.Action(new Dictionary<string,object>{{"action","discard"},{"expected","uploaded"},{"context",key},{"item",file}}); }
        catch (InvalidOperationException) { blocked = true; }
        Check(blocked && File.Exists(encrypted), "pending message protects attachment");
        db.Execute("UPDATE connected_outbox SET status='conflict' WHERE long_id=?",file);
        action("discard",file,"");
        Check(!File.Exists(encrypted), "discarded file cleaned up");
        action("disconnect","","");
        stale = false;
        try { action("review","",""); } catch (InvalidOperationException) { stale = true; }
        Check(stale, "stale client rejected after disconnect");
        // Recreate an old installation that signed out before the ownership migration.
        db.Exec("DROP TRIGGER connected_outbox_owner; DROP VIEW connected_active_outbox;" +
          "DROP TABLE connected_outbox_owners;" +
          "INSERT INTO connected_outbox(long_id,conversation_long_id,item_kind,created_at_utc,updated_at_utc)" +
          " VALUES('old','first','message','','')");
        using (new ConnectedMessaging(store)) { }
        db.Exec("UPDATE connected_account SET user_id='new-account',state='connected'");
        using (new ConnectedMessaging(store)) { }
        Check((string)db.Scalar("SELECT COUNT(*) FROM connected_active_outbox") == "0", "orphan never inherited by next login");
        Check((string)db.Scalar("SELECT status FROM connected_outbox WHERE long_id='old'") == "queued", "legacy work retained");
        Check((string)db.Scalar("SELECT user_id FROM connected_outbox_owners WHERE long_id='old'") == "", "unknown owner stays unknown");
      }
      Console.WriteLine("Connected sync center: " + count + " checks passed.");
      return 0;
    }
  }
}
