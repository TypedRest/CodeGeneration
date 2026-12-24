//! References the generated clients, so that the compiler has to resolve the generated types and check that they line up
//! with the real typedrest crate.
#![deny(warnings)]

#[path = "../generated/generic_sample/mod.rs"]
pub mod generic_sample;
#[path = "../generated/inline_sample/mod.rs"]
pub mod inline_sample;
#[path = "../generated/nested_sample/mod.rs"]
pub mod nested_sample;
#[path = "../generated/reactive_sample/mod.rs"]
pub mod reactive_sample;
#[path = "../generated/sample/mod.rs"]
pub mod sample;
#[path = "../generated/untyped_sample/mod.rs"]
pub mod untyped_sample;

/// Endpoints generated without DTOs, using the ones from another module instead.
#[path = "../generated/own_dtos_sample/mod.rs"]
pub mod own_dtos_sample;

pub mod generic_usage;
pub mod inline_usage;
pub mod nested_usage;
pub mod reactive_usage;
pub mod untyped_usage;
pub mod usage;
