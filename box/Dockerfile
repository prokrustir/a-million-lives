FROM node:26-bookworm-slim

# Add extra packages here: the container has no sudo by design.
RUN apt-get update && apt-get install -y --no-install-recommends \
      bash ca-certificates curl git less openssh-client jq ripgrep procps \
      python3 python3-venv make g++ \
  && curl -fsSL https://cli.github.com/packages/githubcli-archive-keyring.gpg \
      -o /usr/share/keyrings/githubcli.gpg \
  && chmod 644 /usr/share/keyrings/githubcli.gpg \
  && echo "deb [arch=$(dpkg --print-architecture) signed-by=/usr/share/keyrings/githubcli.gpg] https://cli.github.com/packages stable main" \
      > /etc/apt/sources.list.d/github-cli.list \
  && apt-get update && apt-get install -y --no-install-recommends gh \
  && rm -rf /var/lib/apt/lists/*

RUN npm install -g @anthropic-ai/claude-code && claude --version

# Update Claude Code with ./box/start.sh --rebuild
ENV DISABLE_AUTOUPDATER=1 LANG=C.UTF-8 SHELL=/bin/bash

USER node
WORKDIR /workspace
CMD ["sleep", "infinity"]
