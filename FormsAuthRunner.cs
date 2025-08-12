using System;
using System.Web.Security;
using System.Web.Script.Serialization;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace FormsAuthRunner
{
    public class Runner : MarshalByRefObject
    {
        static bool IsSimple(Type t)
        {
            t = Nullable.GetUnderlyingType(t) ?? t;
            return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t == typeof(Guid);
        }

        static object Snapshot(object obj, int depth)
        {
            if (obj == null) return null;
            Type t = obj.GetType();

            if (IsSimple(t)) return obj;

            if (obj is DateTime) return ((DateTime)obj).ToString("o");
            if (obj is DateTimeOffset) return ((DateTimeOffset)obj).ToString("o");
            if (obj is byte[]) return Convert.ToBase64String((byte[])obj);

            if (!(obj is string))
            {
                IEnumerable en = obj as IEnumerable;
                if (en != null)
                {
                    var list = new List<object>();
                    foreach (var item in en) list.Add(Snapshot(item, depth + 1));
                    return list;
                }
            }

            var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                try
                {
                    if (!p.CanRead) continue;
                    if (p.GetIndexParameters().Length != 0) continue;
                    object val = p.GetValue(obj, null);
                    dict[p.Name] = Snapshot(val, depth + 1);
                }
                catch { }
            }

            foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                try { dict[f.Name] = Snapshot(f.GetValue(obj), depth + 1); }
                catch { }
            }

            return dict;
        }

        static string ToBase64FromHex(string hex)
        {
            if (string.IsNullOrEmpty(hex) || (hex.Length % 2) != 0) return null;
            for (int i=0;i<hex.Length;i++)
            {
                char c = hex[i];
                bool ok = (c>='0'&&c<='9')||(c>='A'&&c<='F')||(c>='a'&&c<='f');
                if (!ok) return null;
            }
            byte[] bytes = new byte[hex.Length/2];
            for (int i=0;i<bytes.Length;i++)
                bytes[i] = Convert.ToByte(hex.Substring(i*2,2),16);
            return Convert.ToBase64String(bytes);
        }

        public string DecryptToJson(string enc)
        {
            FormsAuthenticationTicket ticket = null;
            Exception last = null;

            try { ticket = FormsAuthentication.Decrypt(enc); }
            catch (Exception ex) { last = ex; }

            if (ticket == null)
            {
                string b64 = ToBase64FromHex(enc);
                if (!string.IsNullOrEmpty(b64))
                {
                    try { ticket = FormsAuthentication.Decrypt(b64); }
                    catch (Exception ex) { last = ex; }
                }
            }

            if (ticket == null)
            {
                if (last != null)
                    throw new ArgumentException("Failed to decrypt: " + last.GetType().FullName + " - " + last.Message, last);
                throw new ArgumentException("Failed to decrypt (unknown reason).");
            }

            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }
                .Serialize(Snapshot(ticket, 0));
            return json;
        }
    }
}
