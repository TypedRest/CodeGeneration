//! Collection and indexer endpoints that have children of their own, so that types are generated for them rather than the
//! built-in ones being used directly.

use crate::nested_sample::{NestedSampleClient, ProjectElementEndpoint, TeamElementEndpoint, dtos::Team};
use typedrest::Result;

pub async fn sync_and_read_teams(client: &NestedSampleClient) -> Result<Vec<Team>> {
    let teams = client.teams();
    teams.sync().invoke().await?;
    teams.read_all().await
}

pub async fn archive_team(client: &NestedSampleClient, team: &Team) -> Result<()> {
    client.teams().get_for(team)?.archive().invoke().await
}

pub async fn create_team(client: &NestedSampleClient, team: &Team) -> Result<Option<TeamElementEndpoint>> {
    client.teams().create(team).await
}

pub async fn search_and_rename(client: &NestedSampleClient, id: &str) -> Result<ProjectElementEndpoint> {
    let projects = client.projects();
    projects.search().invoke().await?;

    let project = projects.get(id)?;
    project.rename().invoke().await?;
    Ok(project)
}

#[test]
fn uris() {
    let client = NestedSampleClient::new("http://localhost/").unwrap();
    let uris = [
        client.teams().sync().uri().clone(),
        client.teams().get("a").unwrap().archive().uri().clone(),
        client.teams().get("b").unwrap().archive().uri().clone(),
        client.projects().get("c").unwrap().rename().uri().clone(),
        client.admin().reindex().uri().clone(),
    ];
    assert_eq!(
        uris.map(|x| x.path().to_owned()),
        ["/teams/sync", "/teams/a/archive", "/teams/b/archive", "/projects/c/rename", "/admin/reindex"]
    );
}
