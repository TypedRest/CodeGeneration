plugins {
    kotlin("jvm") version "2.5.0"
    kotlin("plugin.serialization") version "2.5.0"
}

repositories {
    mavenCentral()
}

kotlin {
    jvmToolchain(21)
}

sourceSets {
    main {
        kotlin.srcDir("generated/kotlin")
        java.srcDir("generated/java")
    }
}

dependencies {
    implementation("net.typedrest:typedrest:0.34.1")
    implementation("net.typedrest:typedrest-serializers-jackson:0.34.1")
    implementation("net.typedrest:typedrest-serializers-moshi:0.34.1")
    implementation("org.jetbrains.kotlinx:kotlinx-serialization-json:1.13.0")
    compileOnly("org.jspecify:jspecify:1.0.1")
}

tasks.withType<org.jetbrains.kotlin.gradle.tasks.KotlinCompile>().configureEach {
    compilerOptions {
        allWarningsAsErrors.set(true)
    }
}

tasks.withType<JavaCompile>().configureEach {
    options.compilerArgs.addAll(listOf("-Xlint:all", "-Werror"))
}
