import { randomBytes } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const frontendRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const repositoryRoot = resolve(frontendRoot, '..');
const apiProject = resolve(
  repositoryRoot,
  'backend',
  'src',
  'AppointmentHub.API',
  'AppointmentHub.API.csproj',
);
const openApiDocument = resolve(
  repositoryRoot,
  'backend',
  'src',
  'AppointmentHub.API',
  'obj',
  'AppointmentHub.API.json',
);
const generator = resolve(
  frontendRoot,
  'node_modules',
  'ng-openapi-gen',
  'lib',
  'index.js',
);
const generatedOutput = resolve(frontendRoot, 'src', 'app', 'api');

const buildEnvironment = {
  ...process.env,
  ASPNETCORE_ENVIRONMENT: 'Development',
  DOTNET_ENVIRONMENT: 'Development',
  ConnectionStrings__AppointmentHub:
    'Server=localhost;Database=OpenApiGeneration;Integrated Security=true;TrustServerCertificate=true',
  Jwt__Issuer: 'https://openapi-generation.local',
  Jwt__Audience: 'appointmenthub-openapi-generation',
  Jwt__SigningKey: randomBytes(32).toString('base64'),
};

const build = spawnSync(
  'dotnet',
  ['build', apiProject, '-p:OpenApiGenerateDocumentsOnBuild=true'],
  { cwd: repositoryRoot, env: buildEnvironment, stdio: 'inherit' },
);

if (build.error) {
  throw build.error;
}
if (build.status !== 0) {
  process.exit(build.status ?? 1);
}

const generation = spawnSync(
  process.execPath,
  [
    generator,
    '--input',
    openApiDocument,
    '--output',
    generatedOutput,
    '--promises',
    'false',
    '--services',
    'true',
    '--index-file',
    'true',
    '--ignore-unused-models',
    'false',
  ],
  { cwd: frontendRoot, stdio: 'inherit' },
);

if (generation.error) {
  throw generation.error;
}
if (generation.status !== 0) {
  process.exit(generation.status ?? 1);
}
console.log(`Generated Angular API client in ${generatedOutput}`);
