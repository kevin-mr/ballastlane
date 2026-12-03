import { spawn, spawnSync } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../', import.meta.url));
const web = join(root, 'web');
const local = join(root, '.local');
const database = join(local, 'leave.db');
const keyFile = join(local, 'jwt-signing-key');
const authProject = join('src', 'Auth.Api');
const leaveProject = join('src', 'Leave.Api');
const authDll = join('bin', 'Debug', 'net10.0', 'Auth.Api.dll');
const leaveDll = join('bin', 'Debug', 'net10.0', 'Leave.Api.dll');
const angularCli = join(web, 'node_modules', '@angular', 'cli', 'bin', 'ng.js');

function demoEnvironment() {
  const key = readFileSync(keyFile, 'utf8').trim();
  if (!/^[0-9a-f]{64}$/i.test(key)) {
    throw new Error('The file .local/jwt-signing-key must contain 64 hexadecimal characters.');
  }
  return {
    ...process.env,
    DOTNET_ENVIRONMENT: 'Development',
    ASPNETCORE_ENVIRONMENT: 'Development',
    Database__Path: database,
    Jwt__SigningKey: key,
  };
}

function run(command, args, options = {}) {
  const result = spawnSync(command, args, { cwd: root, stdio: 'inherit', ...options });
  if (result.error) {
    throw result.error;
  }
  if (result.status !== 0) {
    throw new Error(`${command} ${args.join(' ')} failed (${result.signal ?? result.status}).`);
  }
}

function npm(command) {
  const options = { cwd: web };
  if (process.platform === 'win32') {
    // npm ships as a batch file on Windows. These subcommands are fixed by this script.
    run(process.env.ComSpec ?? 'cmd.exe', ['/d', '/c', `npm ${command}`], options);
  } else {
    run('npm', [command], options);
  }
}

function setup() {
  mkdirSync(local, { recursive: true });
  try {
    writeFileSync(keyFile, randomBytes(32).toString('hex'), { flag: 'wx', mode: 0o600 });
  } catch (error) {
    if (error.code !== 'EEXIST') {
      throw error;
    }
  }

  const env = demoEnvironment();
  run('dotnet', ['build'], { env });
  run('dotnet', ['tool', 'restore']);
  run('dotnet', ['ef', 'database', 'update', '--no-build',
    '--project', 'src/Infrastructure', '--startup-project', authProject], { env });
  run('dotnet', [authDll, '--seed-demo'], { cwd: join(root, authProject), env });
  npm('ci');
  console.log('Setup complete. Run node scripts/review.mjs start.');
}

function start() {
  if (![database, keyFile, join(root, authProject, authDll), join(root, leaveProject, leaveDll), angularCli]
    .every(path => existsSync(path))) {
    throw new Error('Run node scripts/review.mjs setup first.');
  }

  const env = demoEnvironment();
  const processes = [];
  let stopping = false;

  function stop(exitCode) {
    if (stopping) {
      return;
    }
    stopping = true;
    process.exitCode = exitCode;
    for (const child of processes) {
      child.kill();
    }
  }

  function launch(name, command, args, cwd, environment) {
    const child = spawn(command, args, { cwd, env: environment, stdio: ['ignore', 'inherit', 'inherit'] });
    processes.push(child);
    child.once('error', error => {
      console.error(`${name} failed to start: ${error.message}`);
      stop(1);
    });
    child.once('exit', (code, signal) => {
      if (!stopping) {
        console.error(`${name} stopped (${signal ?? code}).`);
        stop(1);
      }
    });
  }

  process.once('SIGINT', () => stop(0));
  process.once('SIGTERM', () => stop(0));
  launch('Auth API', 'dotnet', [authDll], join(root, authProject),
    { ...env, ASPNETCORE_URLS: 'http://localhost:5100' });
  launch('Leave API', 'dotnet', [leaveDll], join(root, leaveProject),
    { ...env, ASPNETCORE_URLS: 'http://localhost:5200' });
  launch('Angular', process.execPath, [angularCli, 'serve', '--host', 'localhost', '--port', '4200'],
    web, process.env);
}

try {
  switch (process.argv[2]) {
    case 'setup':
      setup();
      break;
    case 'start':
      start();
      break;
    case 'test':
      run('dotnet', ['test']);
      npm('test');
      break;
    default:
      throw new Error('Usage: node scripts/review.mjs <setup|start|test>');
  }
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
