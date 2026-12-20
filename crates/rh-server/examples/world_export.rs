//! Write only public pre-board map data. No simulation or match secrets are needed.
//! cargo run --locked --release -p rh-server --example world_export -- 1 OUT_DIRECTORY
use rh_protocol::{GroundMode, Writer};
use rh_server::map_pool::MapPool;
use sha2::{Digest, Sha256};
use std::{env, fs, path::PathBuf};

fn main() -> Result<(), Box<dyn std::error::Error>> {
    let mut args = env::args().skip(1);
    let seed = args.next().ok_or("expected public seed")?.parse::<u32>()?;
    let dest = PathBuf::from(args.next().ok_or("expected destination directory")?);
    if args.next().is_some() {
        return Err("unexpected arguments".into());
    }
    let (assets, served) = MapPool::start_natural(Some(seed))?.take_served();
    fs::create_dir(&dest)?;
    let map = &assets.arena.map;
    let data = map.layers().ok_or("no layers")?.data();
    let blob = &assets.welcome_map;
    println!(
        "pre-board Grand signature seed={seed} attempt={} map={:08x} size={}x{} anchors={}",
        data.attempt,
        served.hash.ok_or("no hash")?,
        data.w,
        data.h,
        blob.anchor_count()
    );
    let write = |name: &str, bytes: &[u8]| -> std::io::Result<()> {
        fs::write(dest.join(name), bytes)?;
        println!(
            "{:x}  {name} ({} bytes)",
            Sha256::digest(bytes),
            bytes.len()
        );
        Ok(())
    };
    write("tiles.bin", &map.tiles)?;
    for (name, mode) in [
        ("Map.rhmap", GroundMode::Map),
        ("All.rhmap", GroundMode::All),
    ] {
        let mut w = Writer::with_capacity(blob.encoded_len_for_mode(mode));
        blob.write_with_mode(&mut w, mode);
        write(name, &w.finish())?;
    }
    Ok(())
}
