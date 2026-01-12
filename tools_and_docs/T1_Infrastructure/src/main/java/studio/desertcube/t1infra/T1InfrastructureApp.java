package studio.desertcube.t1infra;

import javafx.application.Application;
import javafx.stage.Stage;
import org.springframework.boot.builder.SpringApplicationBuilder;
import org.springframework.context.ConfigurableApplicationContext;
import studio.desertcube.t1infra.admin.AdminWindow;

/**
 * Single process: Spring Boot HTTP on :5055 plus the JavaFX admin window.
 */
public class T1InfrastructureApp extends Application {
    private ConfigurableApplicationContext spring;

    @Override
    public void init() {
        spring = new SpringApplicationBuilder(T1InfraSpring.class)
                .headless(false)
                .run(getParameters().getRaw().toArray(String[]::new));
    }

    @Override
    public void start(Stage stage) {
        spring.getBean(AdminWindow.class).show(stage);
    }

    @Override
    public void stop() {
        if (spring != null) {
            spring.close();
        }
    }

    public static void main(String[] args) {
        launch(args);
    }
}
