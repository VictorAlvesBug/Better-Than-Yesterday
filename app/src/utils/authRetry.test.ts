import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { shouldRetryWithFreshToken } from './authRetry.ts';

describe('renovação do token', () => {
  it('repete a chamada uma vez quando a API responde 401', () => {
    assert.equal(shouldRetryWithFreshToken(401, false), true);
  });

  it('não repete depois da renovação', () => {
    assert.equal(shouldRetryWithFreshToken(401, true), false);
  });

  it('não renova em outro status', () => {
    assert.equal(shouldRetryWithFreshToken(403, false), false);
    assert.equal(shouldRetryWithFreshToken(undefined, false), false);
  });
});
