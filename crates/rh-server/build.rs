//! Builds `maps/natural/` into the binary (P-MAP-ATLAS-1), so a deploy cannot lose its maps: `OUT_DIR/atlas_files.rs`
//! holds the manifest and each file it lists, by name. A file the manifest lists and the folder lacks fails the build.
use std::{env, fs, path::Path};

fn main() {
    let root = env::var("CARGO_MANIFEST_DIR").expect("cargo sets CARGO_MANIFEST_DIR");
    let dir = Path::new(&root).join("maps/natural");
    println!("cargo:rerun-if-changed=build.rs");
    println!("cargo:rerun-if-changed=maps/natural");
    // The manifest and the files it lists, nothing else in the folder. No JSON reader here: each `"file"` key is
    // followed by its quoted name.
    let mut names = Vec::new();
    if let Ok(manifest) = fs::read_to_string(dir.join("manifest.json")) {
        names.push("manifest.json".to_owned());
        for after in manifest.split("\"file\"").skip(1) {
            let name = after.split('"').nth(1).unwrap_or_default();
            assert!(
                dir.join(name).is_file(),
                "maps/natural/manifest.json lists {name:?}, which is not in the folder"
            );
            names.push(name.to_owned());
        }
    }
    let mut out = String::from("pub const FILES: &[(&str, &[u8])] = &[\n");
    for name in names {
        let path = dir.join(&name);
        println!("cargo:rerun-if-changed=maps/natural/{name}");
        out += &format!("    ({name:?}, include_bytes!({path:?})),\n");
    }
    out += "];\n";
    let out_dir = env::var("OUT_DIR").expect("cargo sets OUT_DIR");
    fs::write(Path::new(&out_dir).join("atlas_files.rs"), out).expect("write atlas_files.rs");
}
