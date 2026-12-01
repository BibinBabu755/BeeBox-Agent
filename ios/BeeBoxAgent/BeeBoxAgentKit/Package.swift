// swift-tools-version: 5.9
import PackageDescription

// The parts of the iOS app that can be tested without Xcode: pairing-link parsing (the same rules as
// AgentLink.kt) and the allowlist used by the native /agent proxy. The app target links this package.
let package = Package(
    name: "BeeBoxAgentKit",
    platforms: [.iOS(.v15), .macOS(.v12)],
    products: [
        .library(name: "BeeBoxAgentKit", targets: ["BeeBoxAgentKit"]),
    ],
    targets: [
        .target(name: "BeeBoxAgentKit"),
        .testTarget(name: "BeeBoxAgentKitTests", dependencies: ["BeeBoxAgentKit"]),
    ]
)
