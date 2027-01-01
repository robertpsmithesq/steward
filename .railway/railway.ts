import { defineRailway, image, postgres, project, service } from "railway/iac";

export default defineRailway(() => {
  const Postgres = postgres("Postgres", { region: "us-east4-eqdc4a", volume: { alerts: { usage: { "100": {}, "80": {}, "95": {} } }, allowOnlineResize: true, backupSchedules: ["DAILY", "MONTHLY", "WEEKLY"], region: "us-east4-eqdc4a", sizeMB: 50000 } });
  Postgres.deploy = { multiRegionConfig: { "us-east4-eqdc4a": { numReplicas: 1 } } };
  Postgres.networking = { privateNetworkEndpoint: "postgres" };
  const api = service("api", {
    source: image("ghcr.io/robertpsmithesq/steward:sha-d7998a791c3459781307ac5290de7ad26ac25070"),
    build: { buildEnvironment: "V3", builder: "RAILPACK" },
    start: "",
    healthcheck: "/health/ready",
    healthcheckTimeout: 120,
    preDeploy: "/app/steward-migrate",
    replicas: { "us-east4-eqdc4a": 1 },
    deploy: { registryCredentials: { password: "*****", username: "*****" } },
    networking: { privateNetworkEndpoint: "steward" },
  });

  return project("Steward", {
    variables: { managed: false },
    resources: [api, Postgres],
  });
});
