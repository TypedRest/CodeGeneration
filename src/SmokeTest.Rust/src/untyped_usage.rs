//! Schemas without properties, which have to map to a type serde can handle.

use crate::untyped_sample::{
    UntypedSampleClient,
    dtos::{Pet, PetPetType, Widget},
};
use typedrest::Result;

pub async fn read_widgets(client: &UntypedSampleClient) -> Result<Vec<Widget>> {
    client.widgets().read_all().await
}

pub fn widget() -> Widget {
    Widget {
        name: "Test".into(),
        metadata: Some(serde_json::json!({"owner": "alice"})),
        settings: Some([("build".to_owned(), serde_json::json!({"parallel": true}))].into()),
        // The oneOf variants are merged into one struct, with the discriminator telling them apart
        pet: Some(Pet { pet_type: PetPetType::Cat, lives: Some(9), toy: None, barks: None }),
        ..Default::default()
    }
}

#[test]
fn round_trip() {
    let json = serde_json::to_string(&widget()).unwrap();
    assert!(json.contains(r#""petType":"cat""#), "{json}");
    assert_eq!(serde_json::from_str::<Widget>(&json).unwrap(), widget());
}

#[test]
fn empty_collections() {
    let widget = Widget { name: "Test".into(), ..Default::default() };
    let json = serde_json::to_string(&widget).unwrap();
    assert_eq!(json, r#"{"name":"Test","owners":[],"quotas":{}}"#);

    assert_eq!(serde_json::from_str::<Widget>(r#"{"name":"Test"}"#).unwrap(), widget);
}
