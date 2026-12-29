"""In-place patch for the disposable checkout only. Refuse a different upstream."""
import pathlib,subprocess
def patch(name,before,after,count=1):
 p=pathlib.Path(name)
 raw=p.read_bytes()
 assert raw.count(before)==count, name
 p.write_bytes(raw.replace(before,after))
assert subprocess.check_output(['git','rev-parse','HEAD']).strip()==b'2d3f2ddb06b140c6002cd899bbd63ebe9a1c4cfe'
assert not subprocess.check_output(['git','status','--porcelain','--untracked-files=no'])
patch('src/rufus.c',b'int WINAPI WinMain(',b'int WINAPI OriginalGuiEntry(',2)
with open('src/rufus.c','ab') as f:
 f.write(b'\nextern int NexusInspect(void);\nint WINAPI WinMain(HINSTANCE a,HINSTANCE b,LPSTR s,int n){return NexusInspect();}\n')
with open('src/hash.c','ab') as f:
 f.write(b'\n'+pathlib.Path(__file__).with_name('inspect.inc').read_bytes())
patch('src/rufus.manifest',b'requireAdministrator',b'asInvoker')
patch('.vs/rufus.vcxproj',b'>RequireAdministrator<',b'>AsInvoker<',6)
