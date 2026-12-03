#[path = "../windows-version-resource.rs"]
mod version_resource;

fn main() {
    version_resource::embed(
        "inputflow-launcher",
        "InputFlow.exe",
        "InputFlow Launcher",
        "InputFlow.manifest",
    );
}
