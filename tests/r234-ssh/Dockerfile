FROM ubuntu:26.04
RUN apt-get update -qq && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends openssh-server mysql-client python3 7zip ca-certificates && rm -rf /var/lib/apt/lists/* && mkdir -p /run/sshd && useradd -m -s /bin/bash wowrsfixture && passwd -d wowrsfixture && ssh-keygen -A
# Fail at image build, not after staging or a database creation attempt.
RUN mysql --no-defaults --no-login-paths --version && mysql --no-defaults --no-login-paths --version | grep -E 'Ver 8\.4\.'
COPY sshd_config /etc/ssh/sshd_config.r234
CMD ["/usr/sbin/sshd","-D","-e","-f","/etc/ssh/sshd_config.r234"]
