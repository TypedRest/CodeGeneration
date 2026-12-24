//! Entity types with type arguments.

use crate::generic_sample::{
    GenericSampleClient,
    dtos::{Contact, DuplicateQuery},
};
use std::collections::HashMap;
use typedrest::Result;

pub async fn find_duplicates(client: &GenericSampleClient, threshold: i64) -> Result<Vec<Contact>> {
    client.duplicates().invoke(&DuplicateQuery { threshold }).await
}

pub async fn read_favorites(client: &GenericSampleClient) -> Result<HashMap<String, Vec<Contact>>> {
    client.favorites().read().await
}

pub async fn read_tags(client: &GenericSampleClient, category: &str) -> Result<Vec<String>> {
    client.tags().get(category)?.read().await
}

pub async fn import_contacts(client: &GenericSampleClient, contacts: &Vec<Contact>) -> Result<()> {
    client.import().invoke(contacts).await
}

pub async fn read_groups(client: &GenericSampleClient) -> Result<Vec<Vec<Contact>>> {
    client.groups().read_all().await
}
