#[path = "../windows-version-resource.rs"]
mod version_resource;

fn main() {
    version_resource::embed(
        "inputflow-agent",
        "inputflow-agent.exe",
        "InputFlow Agent",
        "inputflow-agent.manifest",
    );
}
