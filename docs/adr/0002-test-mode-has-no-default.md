# Test mode must be set explicitly

When a request omits `test`, the ComGate API treats the payment as production. The library departs from that: `ComgateOptions` has no default for test mode, and options validation fails at startup unless the consumer sets it to true or false. If a development environment silently created production payments, it would be the most expensive mistake this library could allow, and setting the flag explicitly costs one configuration line.
