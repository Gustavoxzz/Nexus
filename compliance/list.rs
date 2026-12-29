// Inventory only. Never resolve installer paths or execute scripts.
fn main() -> Result<(),Box<dyn std::error::Error>> {
    let file = std::fs::File::open(std::env::args_os().nth(1).ok_or("missing installer")?)?;
    let setup = inno::Inno::new(file)?;
    for entry in setup.file_entries() {
        println!("{}", entry.destination().unwrap_or_default());
    }
    Ok(())
}
