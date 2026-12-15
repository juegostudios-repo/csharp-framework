# Agent Instructions

## Testing

- Test: does a change add a Redis call to code that runs while the process starts, such as the first step of a cron loop, a subscription made in a constructor, or a backplane start? Then check it in a fresh process whose first Redis call is that code, with several jobs starting at once, and compare the number of connections Redis reports (`CLIENT LIST`) and the subscriber count (`PUBSUB NUMSUB`) against what one connection should give, before and after a forced garbage collection. The test suite cannot show this: `RedisFixture` opens the shared connection before the code under test runs, so every test starts with Redis already connected.
