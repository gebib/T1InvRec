package studio.desertcube.t1infra;

import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.boot.context.properties.EnableConfigurationProperties;
import studio.desertcube.t1infra.config.InfraProperties;

@SpringBootApplication
@EnableConfigurationProperties(InfraProperties.class)
public class T1InfraSpring {
}
