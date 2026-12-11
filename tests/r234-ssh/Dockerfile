FROM ubuntu:24.04
RUN apt-get update -qq && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends openssh-server mysql-client python3 7zip ca-certificates && rm -rf /var/lib/apt/lists/* && mkdir -p /run/sshd && useradd -m -s /bin/bash wowrsfixture && passwd -d wowrsfixture && ssh-keygen -A
COPY sshd_config /etc/ssh/sshd_config.r234
CMD ["/usr/sbin/sshd","-D","-e","-f","/etc/ssh/sshd_config.r234"]
