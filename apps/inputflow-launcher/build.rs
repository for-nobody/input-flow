fn main() {
    if std::env::var("CARGO_CFG_TARGET_OS").as_deref() == Ok("windows") {
        println!("cargo:rerun-if-changed=InputFlow.manifest");
        println!("cargo:rustc-link-arg-bin=inputflow-launcher=/MANIFEST:EMBED");
        println!(
            "cargo:rustc-link-arg-bin=inputflow-launcher=/MANIFESTINPUT:{}",
            std::path::Path::new(&std::env::var_os("CARGO_MANIFEST_DIR").unwrap())
                .join("InputFlow.manifest")
                .display()
        );
    }
}
