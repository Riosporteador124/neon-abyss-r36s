#!/usr/bin/env python3
from pathlib import Path
import argparse, hashlib, sys, os, json, tarfile, shutil, subprocess, zipfile, tempfile
here=Path(__file__).resolve().parent
t=here/'tools'
sys.path.insert(0,str(t))
meta=json.loads((t/'inputs.json').read_text(encoding='utf8'))
ver=meta['unity_version']
def report(n,title,detail='SELECT + START PARA CANCELAR',rc=0):
    print(n,title,detail,flush=True)
    if os.getenv('DANI_PREP_STATUS'):
        p=Path(os.environ['DANI_PREP_STATUS'])
        tmp=p.with_suffix('.tmp')
        tmp.write_text(f"{n}\n{title}\n{detail}\n{rc}\n",encoding='utf8')
        os.replace(tmp,p)
def digest(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for block in iter(lambda:f.read(1048576),b''):h.update(block)
    return h.hexdigest()
def valid(root,files):
    return all((root/n).is_file() and digest(root/n)==h for n,h in files.items())
PAD='assets/bin/Data/Managed/NeonAbyssPad.dll'
PAD_FILE=t/'managed/NeonAbyssPad.dll'
OLD_PAD='01db0ccee74efc83340829525ed0f82cc300d45756a668412a31da46c023c3ed'
R6_PAD='2c6a80a57bf8b8a276aa509ab93c635f7fcb4bf70eba472b42ac6d3be615c7ec'
R6_GAME='86571abc7ec77add2d48c139fd494d8e12cdc2ac7c2ddeed66a36d30138589ef'
DLL='assets/bin/Data/Managed/Assembly-CSharp.dll'
def run_patch(work,source,output,*options):
    if os.name=='nt':dn=t/'windows/dotnet/dotnet.exe'
    else:
        dn=work/'dotnet/dotnet'
        if digest(t/'dotnet-runtime.tar.gz')!=meta['dotnet']:raise ValueError('Runtime .NET incorrecto')
        with tarfile.open(t/'dotnet-runtime.tar.gz') as tar:tar.extractall(dn.parent,filter='data')
    env=dict(os.environ,DOTNET_SYSTEM_GLOBALIZATION_INVARIANT='1',DOTNET_NOLOGO='1',DOTNET_CLI_HOME=str(work),DOTNET_CLI_TELEMETRY_OPTOUT='1')
    subprocess.run([str(dn),str(t/'managed/Patch.dll'),str(source),str(output),*options],env=env,check=True)
def offline_upgrade(src,game):
    if src.getinfo(DLL).file_size!=1829888 or hashlib.sha256(src.read(DLL)).hexdigest()!=R6_GAME:
        raise ValueError('La biblioteca del juego no coincide con R6. Se conserva la instalación.')
    with tempfile.TemporaryDirectory(dir=game,prefix='.r7-') as td:
        work=Path(td)
        base=work/'base';base.mkdir()
        patched=work/'patched';patched.mkdir()
        total=0
        for entry in src.infolist():
            name=Path(entry.filename).name
            if entry.filename!='assets/bin/Data/Managed/'+name or not name.endswith('.dll'):continue
            total+=entry.file_size
            if total>32*1024*1024 or ':' in name:raise ValueError('Managed no reconocido')
            with src.open(entry) as inp,(base/name).open('xb') as out:shutil.copyfileobj(inp,out,1048576)
        shutil.copyfile(PAD_FILE,patched/PAD_FILE.name)
        run_patch(work,base,patched,'--upgrade-r6')
        return (patched/'Assembly-CSharp.dll').read_bytes()
def installed_pad(apk):
    with zipfile.ZipFile(apk) as z:
        info=z.getinfo(PAD)
        if info.file_size>1048576:raise ValueError('Controlador desconocido')
        return hashlib.sha256(z.read(info)).hexdigest()
def inventory(root):
    game=root/'game'
    record=json.loads((game/'.neonabyss-ready').read_text(encoding='utf8'))
    items=record['files']
    if record['id']!=meta['id'] or not isinstance(items,dict) or not {'neonabyss.apk','lib/libunity.so'}<=items.keys():
        raise ValueError('Instalacion desconocida')
    for n,size in items.items():
        if Path(n).anchor or '..' in Path(n).parts or (n!='neonabyss.apk' and (game/n).stat().st_size!=size):
            raise ValueError('Revisar '+n)
    return record
def ready(root):
    try:
        r=inventory(root)
        apk=root/'game/neonabyss.apk'
        if apk.stat().st_size!=r['files']['neonabyss.apk'] or installed_pad(apk)!=digest(PAD_FILE):return False
        with zipfile.ZipFile(apk) as z:
            return z.getinfo(DLL).file_size<4*1024*1024 and hashlib.sha256(z.read(DLL)).hexdigest()==r.get('r7_assembly')
    except (OSError,ValueError,KeyError,TypeError,zipfile.BadZipFile):
        return False
def update_controls(root):
    game=root/'game'
    record=inventory(root)
    apk=game/'neonabyss.apk'
    size=record['files']['neonabyss.apk']
    old,new=installed_pad(apk),digest(PAD_FILE)
    pending=game/'.neonabyss-pad.pending'
    if old in (OLD_PAD,R6_PAD) and size==apk.stat().st_size:
        report(10,'ACTUALIZANDO NEON ABYSS A R7')
        tmp=game/'.neonabyss-pad.tmp'
        if tmp.is_symlink() or pending.is_symlink():raise ValueError('Temporal no valido')
        if shutil.disk_usage(game).free+(tmp.stat().st_size if tmp.exists() else 0)<size+(128<<20):
            raise OSError('Deja 600 MiB libres para actualizar Neon Abyss')
        if tmp.exists():tmp.unlink()
        with zipfile.ZipFile(apk) as src:
            names=src.namelist()
            if len(set(names))!=len(names) or any(n.upper().startswith('META-INF/') for n in names):
                raise ValueError('Paquete no reconocido')
            patched=offline_upgrade(src,game)
            assembly=hashlib.sha256(patched).hexdigest()
            with zipfile.ZipFile(tmp,'x') as dst:
                for i,entry in enumerate(src.infolist()):
                    if i%12==0:report(12+int(i*60/len(names)),'ACTUALIZANDO NEON ABYSS A R7')
                    if entry.filename in (PAD,DLL):
                        dst.writestr(entry,PAD_FILE.read_bytes() if entry.filename==PAD else patched)
                    else:
                        with src.open(entry) as f,dst.open(entry,'w') as out:
                            shutil.copyfileobj(f,out,1048576)
        report(80,'VERIFICANDO NEON ABYSS R7')
        with zipfile.ZipFile(tmp) as z:
            if z.namelist()!=names or z.testzip() or installed_pad(tmp)!=new or z.read(DLL)!=patched:
                raise ValueError('Error al verificar R7')
        pending.write_text(json.dumps([size,tmp.stat().st_size,new,assembly]),encoding='utf8')
        os.replace(tmp,apk)
    else:
        if old!=new or not pending.is_file() or pending.is_symlink():
            raise ValueError('Carpeta game no reconocida. Se conserva sin cambios.')
        with zipfile.ZipFile(apk) as z:assembly=hashlib.sha256(z.read(DLL)).hexdigest()
        if json.loads(pending.read_bytes())!=[size,apk.stat().st_size,new,assembly]:
            raise ValueError('Actualización R7 no reconocida')
    record['r7_assembly']=assembly
    record['files']['neonabyss.apk']=apk.stat().st_size
    marker=game/'.neonabyss-ready.tmp'
    if marker.is_symlink():raise ValueError('Temporal no valido')
    marker.write_text(json.dumps(record),encoding='utf8')
    os.replace(marker,game/'.neonabyss-ready')
    pending.unlink(missing_ok=True)
    if not ready(root):raise ValueError('Revisar los controles')
def install(root):
    if ready(root):return
    if (root/'game').exists():
        return update_controls(root)
    from convert import convert
    from stage import stage
    from pmunity import player
    from fmod_extract import extract_banks
    original=root/'gamedata'
    src=next((f.parent.parent for f in original.rglob('globalgamemanagers') if f.parent.name=='NeonAbyss_Data'),None)
    if not src:raise ValueError("Falta la carpeta NeonAbyss_Data en gamedata.")
    work=root/'.neonabyss-work'
    if work.is_symlink():raise ValueError('Directorio temporal no valido')
    work.mkdir(exist_ok=True)
    if shutil.disk_usage(root).free + sum(f.stat().st_size for f in work.rglob('*') if f.is_file()) < (5<<30):
        raise OSError("Se requieren 5 GiB libres ademas de los originales.")
    report(2,'COMPROBANDO NEON ABYSS PC')
    for i,(name,h) in enumerate(meta['files'].items()):
        if not (src/name).is_file() or digest(src/name)!=h:raise ValueError('Falta o no coincide '+name)
        if i%16==0:report(2+int(i*11/len(meta['files'])),'COMPROBANDO NEON ABYSS')
    official=work/'player'
    if not valid(official,meta['player']):
        report(14,'DESCARGANDO UNITY ARMV7','MODULO OFICIAL DE UNITY')
        local=original/Path(meta['url']).name
        player.fetch(ver,str(official),installer=str(local) if local.is_file() else meta['url'])
        if not valid(official,meta['player']):raise ValueError("Unity incorrecto")
    data=src/'NeonAbyss_Data'
    windows=os.name=='nt'
    hlsl=t/('windows/pmhlslcc.exe' if windows else 'pmhlslcc')
    steps={'shaders':(20,'CONVIRTIENDO SHADERS GLES3'),'textures':(43,'OPTIMIZANDO TEXTURAS ASTC'),'settings':(64,'AJUSTANDO GRAFICOS'),'quality':(66,'PERFIL R36S MAX')}
    convert(data,work,hlsl,4 if windows else 2,lambda n: report(*steps[n]))
    report(68,'PREPARANDO SONIDO FMOD')
    if not (work/'audio.ok').exists():
        result=extract_banks(data/'StreamingAssets',work/'audio')
        if result['samples']!=1255 or result['events']!=439:raise ValueError('Bancos de audio incompatibles')
        (work/'audio.ok').write_text('ok')
    report(70,'ADAPTANDO EL MANDO Y MONO')
    managed=work/'managed'
    managed.mkdir(exist_ok=True)
    shutil.copyfile(t/'managed/NeonAbyssPad.dll',managed/'NeonAbyssPad.dll')
    run_patch(work,data/'Managed',managed)
    report(78,'CREANDO LOS DATOS LOCALES')
    out=stage(src,work,sorted(managed.glob('*.dll')))
    report(95,'VERIFICANDO DATOS')
    for key in ['lib/libunity.so','lib/libmonobdwgc-2.0.so','Game_Data/StreamingAssets/rooms','Game_Data/StreamingAssets/actor','fmod/fmod.pak','fmod/fmod.idx','plugins.map','neonabyss.apk']:
        if not (out/key).is_file() or (out/key).stat().st_size==0: raise ValueError('Falta '+key)
    files={f.relative_to(out).as_posix():f.stat().st_size for f in out.rglob('*') if f.is_file() and f.name!='.neonabyss-ready'}
    (out/'.neonabyss-ready').write_text(json.dumps({'id':meta['id'],'files':files,'r7_assembly':digest(managed/'Assembly-CSharp.dll')}),'utf8')
    os.replace(out,root/'game')
    if not ready(root):raise ValueError('Preparacion incompleta')
    if work.resolve().parent==root.resolve() and work.name=='.neonabyss-work' and not work.is_symlink():
        shutil.rmtree(work,ignore_errors=True)
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('--root',type=Path,default=here)
    ap.add_argument('--check',action='store_true')
    arg=ap.parse_args()
    if arg.check:sys.exit(0 if ready(arg.root) else 1)
    try:
        install(arg.root.resolve())
        report(100,'NEON ABYSS LISTO','',1)
    except (Exception,SystemExit) as exc:
        report(0,'NO SE PUDO PREPARAR',str(exc)[0:85],-1)
        raise
