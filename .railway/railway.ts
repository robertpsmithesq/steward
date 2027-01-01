import { defineRailway, postgres, project, service } from "railway/iac";

export default defineRailway(() => {
  const Postgres = postgres("Postgres", { region: "us-east4-eqdc4a", volume: { alerts: { usage: { "100": {}, "80": {}, "95": {} } }, allowOnlineResize: true, backupSchedules: ["DAILY", "MONTHLY", "WEEKLY"], region: "us-east4-eqdc4a", sizeMB: 50000 } });
  Postgres.deploy = { multiRegionConfig: { "us-east4-eqdc4a": { numReplicas: 1 } } };
  Postgres.networking = { privateNetworkEndpoint: "postgres" };
  // Infrastructure ownership:
  // GitHub Actions manages the deployed API image by immutable digest.
  // Railway manages registry credentials and environment variables.
  // This definition manages persistent service infrastructure.
  // Never introduce an API image source without reconciling CI/CD ownership.
  // Review infrastructure plans before applying changes to production.
  const api = service("api", {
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
