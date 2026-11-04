# Unity's modal "Opening file failed" (a file still mapped, error 1224) freezes the editor until someone clicks. While a round holds the editor: Try Again, up to 20 times.
Add-Type @'
using System; using System.Text; using System.Runtime.InteropServices;
public class D1 { public delegate bool E(IntPtr h, IntPtr l);
[DllImport("user32.dll")] public static extern bool EnumWindows(E e, IntPtr l);
[DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr p, E e, IntPtr l);
[DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
public static int Click(){ int n=0; EnumWindows((h,l)=>{var s=new StringBuilder(64); GetWindowText(h,s,64); if(s.ToString()=="Opening file failed"){ EnumChildWindows(h,(c,m)=>{var t=new StringBuilder(32); GetWindowText(c,t,32); if(t.ToString()=="Try Again"){PostMessage(c,0x00F5,IntPtr.Zero,IntPtr.Zero); n++;} return true;},IntPtr.Zero);} return true;},IntPtr.Zero); return n;}}
'@
$clicks = 0
while ($clicks -lt 20) { Start-Sleep 6; $clicks += [D1]::Click() }
