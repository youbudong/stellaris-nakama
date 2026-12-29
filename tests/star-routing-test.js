// Three-client star-routing smoke test.
// Requires @heroiclabs/nakama-js 2.8.x.
const { Client } = require('@heroiclabs/nakama-js');

(async () => {
  const host = process.env.NAKAMA_HOST || '127.0.0.1';
  const port = process.env.NAKAMA_PORT || '7350';
  const ssl = process.env.NAKAMA_SSL === 'true';
  const key = process.env.NAKAMA_KEY || 'defaultkey';
  const client = new Client(key, host, port, ssl);
  const suffix = Date.now();
  const hostSession = await client.authenticateDevice('star-host-' + suffix, true);
  const guest1Session = await client.authenticateDevice('star-guest1-' + suffix, true);
  const guest2Session = await client.authenticateDevice('star-guest2-' + suffix, true);

  const payload = {
    cross_play: true,
    custom_data: { host_country_id: '4294967295', max_players: '32' },
    description: 'AA==',
    game_type: '0',
    mod: '',
    platform: 'steam',
    product: 'augustus',
    public: true,
    server_name: 'startest',
    status: 'lobby',
    tags: [],
    version: 'test',
  };

  const rpc = await client.rpc(hostSession, 'create_jomini_match', payload);
  const matchId = (typeof rpc.payload === 'string' ? JSON.parse(rpc.payload) : rpc.payload).match_id;

  const hostSock = client.createSocket(false, false);
  const guest1Sock = client.createSocket(false, false);
  const guest2Sock = client.createSocket(false, false);
  const received = { host: [], guest1: [], guest2: [] };
  hostSock.onmatchdata = (md) => received.host.push(md.op_code);
  guest1Sock.onmatchdata = (md) => received.guest1.push(md.op_code);
  guest2Sock.onmatchdata = (md) => received.guest2.push(md.op_code);

  await hostSock.connect(hostSession, true);
  await guest1Sock.connect(guest1Session, true);
  await guest2Sock.connect(guest2Session, true);
  await hostSock.joinMatch(matchId);
  await guest1Sock.joinMatch(matchId);
  await guest2Sock.joinMatch(matchId);
  await new Promise((resolve) => setTimeout(resolve, 1000));

  await hostSock.sendMatchState(matchId, 201, new Uint8Array([1]));
  await new Promise((resolve) => setTimeout(resolve, 500));
  await guest1Sock.sendMatchState(matchId, 202, new Uint8Array([2]));
  await new Promise((resolve) => setTimeout(resolve, 3000));

  console.log('match', matchId);
  console.log('received', JSON.stringify(received));
  const ok =
    received.guest1.includes(201) &&
    received.guest2.includes(201) &&
    received.host.includes(202) &&
    !received.guest2.includes(202) &&
    !received.guest1.includes(202);
  console.log(ok ? 'STAR_ROUTING_OK' : 'STAR_ROUTING_FAIL');
  process.exit(ok ? 0 : 2);
})().catch((err) => {
  console.error('ERR', err && (err.stack || err.message || err));
  process.exit(1);
});
