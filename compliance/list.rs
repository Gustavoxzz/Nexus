// Fixed output slots. Never resolve installer paths or execute scripts.
use std::io::Read;
fn main() -> Result<(),Box<dyn std::error::Error>> {
    let file = std::fs::File::open(std::env::args_os().nth(1).ok_or("missing installer")?)?;
    let mut setup = inno::Inno::new(file)?;
    let names = ["LibreHardwareMonitorLib.dll","LibreHardwareMonitor-PawnIO-README.txt",
                 "LibreHardwareMonitor-PawnIO-COPYING.txt","ResetExplode-MIT.txt","Nexus.dll"];
    for entry in setup.file_entries() {
        println!("{}", entry.destination().unwrap_or_default());
    }
    let mut files = setup.streaming_files(|e| e.file().destination().is_some_and(|p|
        names.contains(&p.as_str().rsplit('\\').next().unwrap_or_default())));
    while let Some(result) = files.next() {
        let (entry,reader) = result?;
        let path = entry.file().destination().ok_or("missing name")?;
        let index = names.iter().position(|n| Some(*n)==path.as_str().rsplit('\\').next()).ok_or("unknown")?;
        let mut out = std::fs::File::create_new(format!("slot{index}"))?;
        if std::io::copy(&mut reader.take(33554432), &mut out)? >= 33554432 {return Err("oversize".into())}
    }
    Ok(())
}
