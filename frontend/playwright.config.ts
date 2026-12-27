import { defineConfig, devices } from '@playwright/test';

// The whole platform must be running with the demo data:
//   docker compose -f compose.dev.yml up --build -d --wait
export default defineConfig({
  testDir: './e2e',
  timeout: 45_000,
  expect: { timeout: 12_000 },
  fullyParallel: true,
  workers: 3,
  retries: 0,
  reporter: [['list']],
  use: {
    baseURL: process.env.E2E_URL ?? 'http://localhost:8080',
    trace: 'retain-on-failure',
    ...devices['Moto G4'],
  },
});
